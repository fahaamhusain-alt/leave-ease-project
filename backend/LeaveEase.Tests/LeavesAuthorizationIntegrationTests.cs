using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LeaveEase.Api.Data;
using LeaveEase.Api.Domain.Entities;
using LeaveEase.Api.DTOs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LeaveEase.Tests;

public sealed class LeavesAuthorizationIntegrationTests : IClassFixture<LeavesAuthorizationIntegrationTests.TestApiFactory>
{
    private readonly HttpClient _client;

    public LeavesAuthorizationIntegrationTests(TestApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Employee_CannotAccessManagerEndpoints_Returns403Forbidden()
    {
        var empLogin = await LoginAsync("employee@leaveease.com", "Employee@123");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", empLogin.Token);

        var teamRes = await _client.GetAsync("/api/v1/leaves/team-requests");
        Assert.Equal(HttpStatusCode.Forbidden, teamRes.StatusCode);

        var approveRes = await _client.PostAsJsonAsync("/api/v1/leaves/requests/1/approve", new ReviewLeaveRequestDto());
        Assert.Equal(HttpStatusCode.Forbidden, approveRes.StatusCode);
    }

    [Fact]
    public async Task EndToEnd_EmployeeSubmitsLeave_ManagerApproves_BalanceDeducted()
    {
        // 1. Employee logs in and checks Annual balance
        var empLogin = await LoginAsync("employee@leaveease.com", "Employee@123");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", empLogin.Token);

        var balancesBefore = await _client.GetFromJsonAsync<List<LeaveBalanceDto>>("/api/v1/leaves/balances");
        Assert.NotNull(balancesBefore);
        var annualBefore = balancesBefore.Single(b => b.LeaveType == "Annual");

        // 2. Employee submits a 2-day Annual leave request
        var createRes = await _client.PostAsJsonAsync("/api/v1/leaves/requests", new CreateLeaveRequestDto
        {
            LeaveType = LeaveType.Annual,
            StartDate = new DateOnly(2027, 2, 10),
            EndDate = new DateOnly(2027, 2, 11),
            Reason = "Integration test leave request"
        });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var created = await createRes.Content.ReadFromJsonAsync<LeaveRequestResponseDto>();
        Assert.NotNull(created);
        Assert.Equal("Pending", created.Status);
        Assert.Equal(2, created.TotalDays);

        // 3. Manager logs in and approves the request
        var mgrLogin = await LoginAsync("manager@leaveease.com", "Manager@123");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", mgrLogin.Token);

        var approveRes = await _client.PostAsJsonAsync(
            $"/api/v1/leaves/requests/{created.Id}/approve",
            new ReviewLeaveRequestDto { ManagerComment = "Approved in integration test" });
        Assert.Equal(HttpStatusCode.OK, approveRes.StatusCode);
        var approved = await approveRes.Content.ReadFromJsonAsync<LeaveRequestResponseDto>();
        Assert.NotNull(approved);
        Assert.Equal("Approved", approved.Status);

        // 4. Employee verifies remaining Annual balance was atomically deducted by 2 days
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", empLogin.Token);
        var balancesAfter = await _client.GetFromJsonAsync<List<LeaveBalanceDto>>("/api/v1/leaves/balances");
        var annualAfter = balancesAfter!.Single(b => b.LeaveType == "Annual");
        Assert.Equal(annualBefore.RemainingDays - 2, annualAfter.RemainingDays);
    }

    [Fact]
    public async Task Manager_CannotApproveOwnLeave_Returns403Forbidden()
    {
        var mgrLogin = await LoginAsync("manager@leaveease.com", "Manager@123");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", mgrLogin.Token);

        var createRes = await _client.PostAsJsonAsync("/api/v1/leaves/requests", new CreateLeaveRequestDto
        {
            LeaveType = LeaveType.Casual,
            StartDate = new DateOnly(2027, 3, 5),
            EndDate = new DateOnly(2027, 3, 5),
            Reason = "Manager personal errand"
        });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var created = await createRes.Content.ReadFromJsonAsync<LeaveRequestResponseDto>();

        var selfApproveRes = await _client.PostAsJsonAsync(
            $"/api/v1/leaves/requests/{created!.Id}/approve",
            new ReviewLeaveRequestDto());
        Assert.Equal(HttpStatusCode.Forbidden, selfApproveRes.StatusCode);
    }

    [Fact]
    public async Task Register_CreatesEmployeeWithDefaultBalances_AndBlocksDuplicateEmail()
    {
        var registerRes = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            FullName = "Neha Kulkarni",
            Email = "neha.kulkarni@leaveease.com",
            Department = "QA",
            Password = "Employee@123"
        });
        Assert.Equal(HttpStatusCode.Created, registerRes.StatusCode);

        var auth = await registerRes.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(auth);
        Assert.Equal("Employee", auth!.User.Role);
        Assert.False(string.IsNullOrWhiteSpace(auth.Token));

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

        var balances = await _client.GetFromJsonAsync<List<LeaveBalanceDto>>("/api/v1/leaves/balances");
        Assert.NotNull(balances);
        Assert.Equal(3, balances!.Count);
        Assert.Equal(18, balances.Single(b => b.LeaveType == "Annual").RemainingDays);

        var managerEndpointRes = await _client.GetAsync("/api/v1/leaves/team-requests");
        Assert.Equal(HttpStatusCode.Forbidden, managerEndpointRes.StatusCode);

        var duplicateRes = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterRequest
        {
            FullName = "Neha Duplicate",
            Email = "neha.kulkarni@leaveease.com",
            Department = "QA",
            Password = "Employee@123"
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicateRes.StatusCode);
    }

    private async Task<LoginResponse> LoginAsync(string email, string password)
    {
        var res = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest
        {
            Email = email,
            Password = password
        });
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<LoginResponse>())!;
    }

    public sealed class TestApiFactory : WebApplicationFactory<Program>, IDisposable
    {
        private readonly SqliteConnection _connection = new("DataSource=:memory:");

        public TestApiFactory()
        {
            _connection.Open();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<LeaveEaseDbContext>));
                if (descriptor is not null)
                {
                    services.Remove(descriptor);
                }

                services.AddDbContext<LeaveEaseDbContext>(options =>
                    options.UseSqlite(_connection));
            });
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                _connection.Dispose();
            }
        }
    }
}
