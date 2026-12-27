using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using AddSolBackend;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

public class ApiFactory : WebApplicationFactory<Program>
{
    public const string Username = "test-admin";
    public static readonly string Password = Guid.NewGuid().ToString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("AdminUser:Username", Username);
        builder.UseSetting("AdminUser:Password", Password);
        builder.ConfigureServices(services =>
        {
            // Swap SQL Server for an in-memory database.
            foreach (var d in services.Where(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>)
                || d.ServiceType == typeof(IDbContextOptionsConfiguration<AppDbContext>)).ToList())
                services.Remove(d);
            services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase("tests"));
        });
    }
}

public class ApiTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;
    public ApiTests(ApiFactory factory) => _client = factory.CreateClient();

    private record LoginResult(string Token);

    private async Task SignIn()
    {
        var res = await _client.PostAsJsonAsync("/api/auth/login", new { ApiFactory.Username, ApiFactory.Password });
        res.EnsureSuccessStatusCode();
        var body = await res.Content.ReadFromJsonAsync<LoginResult>();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.Token);
    }

    [Fact]
    public async Task Employees_are_rejected_without_a_token() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/employees")).StatusCode);

    [Fact]
    public async Task Employees_are_rejected_with_a_forged_token()
    {
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "fake-jwt-token");
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/employees")).StatusCode);
    }

    [Fact]
    public async Task Login_fails_with_the_wrong_password()
    {
        var res = await _client.PostAsJsonAsync("/api/auth/login", new { ApiFactory.Username, Password = "wrong" });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Employee_can_be_created_read_updated_and_deleted()
    {
        await SignIn();
        var created = await _client.PostAsJsonAsync("/api/employees", new { Name = "Aisha", Role = "Engineer", Status = "Online" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var employee = (await created.Content.ReadFromJsonAsync<Employee>())!;

        employee.Role = "Lead Engineer";
        var updated = await _client.PutAsJsonAsync($"/api/employees/{employee.Id}", employee);
        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
        var read = await _client.GetFromJsonAsync<Employee>($"/api/employees/{employee.Id}");
        Assert.Equal("Lead Engineer", read!.Role);

        Assert.Equal(HttpStatusCode.NoContent, (await _client.DeleteAsync($"/api/employees/{employee.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"/api/employees/{employee.Id}")).StatusCode);
    }
}
