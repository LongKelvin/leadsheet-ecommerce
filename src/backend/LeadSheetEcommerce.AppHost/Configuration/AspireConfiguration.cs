namespace LeadSheetEcommerce.AppHost.Configuration;

/// <summary>
/// Environment-specific configuration settings for the AppHost.
/// Supports Development, Staging, and Production environments.
/// </summary>
public class AspireConfiguration
{
    public LoggingConfiguration Logging { get; set; } = new();
    public AspireDashboardConfiguration Aspire { get; set; } = new();
    public Dictionary<string, string> ConnectionStrings { get; set; } = new();
    public Dictionary<string, ServiceConfiguration> Services { get; set; } = new();
    public InfrastructureConfiguration Infrastructure { get; set; } = new();
    public OpenTelemetryConfiguration OpenTelemetry { get; set; } = new();
    public HealthChecksConfiguration HealthChecks { get; set; } = new();
}

public class LoggingConfiguration
{
    public Dictionary<string, string> LogLevel { get; set; } = new();
}

public class AspireDashboardConfiguration
{
    public DashboardSettings Dashboard { get; set; } = new();
}

public class DashboardSettings
{
    public bool Enabled { get; set; } = true;
    public int Port { get; set; } = 18888;
    public string OtlpEndpoint { get; set; } = "http://localhost:18889";
}

public class ServiceConfiguration
{
    public int HttpPort { get; set; }
    public int? HttpsPort { get; set; }
    public string HealthCheck { get; set; } = "/health";
    public string? Database { get; set; }
    public Dictionary<string, object>? Features { get; set; }
}

public class InfrastructureConfiguration
{
    public PostgreSQLConfiguration PostgreSQL { get; set; } = new();
    public RedisConfiguration Redis { get; set; } = new();
    public RabbitMQConfiguration RabbitMQ { get; set; } = new();
    public ElasticsearchConfiguration Elasticsearch { get; set; } = new();
    public MinIOConfiguration MinIO { get; set; } = new();
}

public class PostgreSQLConfiguration
{
    public int Port { get; set; } = 5432;
    public string User { get; set; } = "leadsheet_user";
    public string Password { get; set; } = "admin@123";
    public List<string> Databases { get; set; } = new();
}

public class RedisConfiguration
{
    public int Port { get; set; } = 6379;
    public string? Password { get; set; }
}

public class RabbitMQConfiguration
{
    public int Port { get; set; } = 5672;
    public int ManagementPort { get; set; } = 15672;
    public string User { get; set; } = "leadsheet_rabbit";
    public string Password { get; set; } = "admin@123";
}

public class ElasticsearchConfiguration
{
    public int Port { get; set; } = 9200;
    public string ClusterName { get; set; } = "leadsheet-cluster";
}

public class MinIOConfiguration
{
    public int ApiPort { get; set; } = 9000;
    public int ConsolePort { get; set; } = 9001;
    public string RootUser { get; set; } = "leadsheet_minio";
    public string RootPassword { get; set; } = "admin@123";
    public List<string> Buckets { get; set; } = new();
}

public class OpenTelemetryConfiguration
{
    public string ServiceName { get; set; } = "LeadSheetEcommerce.AppHost";
    public string ServiceVersion { get; set; } = "1.0.0";
    public ExportersConfiguration Exporters { get; set; } = new();
}

public class ExportersConfiguration
{
    public ExporterSettings Console { get; set; } = new();
    public OtlpExporterSettings OTLP { get; set; } = new();
}

public class ExporterSettings
{
    public bool Enabled { get; set; }
}

public class OtlpExporterSettings : ExporterSettings
{
    public string Endpoint { get; set; } = "http://localhost:18889";
}

public class HealthChecksConfiguration
{
    public bool Enabled { get; set; } = true;
    public int IntervalSeconds { get; set; } = 30;
    public int TimeoutSeconds { get; set; } = 10;
}
