var builder = DistributedApplication.CreateBuilder(args);

var postgresPassword = builder.AddParameter("postgres-password", "postgres", secret: true);

var postgres = builder.AddPostgres("postgres", password: postgresPassword)
    .WithDataVolume();

var db = postgres.AddDatabase("carwashdb");

var rabbitUser = builder.AddParameter("rabbit-user", "guest");
var rabbitPass = builder.AddParameter("rabbit-pass", "guest", secret: true);

var rabbitmq = builder.AddRabbitMQ("rabbitmq", userName: rabbitUser, password: rabbitPass)
    .WithManagementPlugin();

var api = builder.AddProject<Projects.CarWash_Api>("api")
    .WithHttpHealthCheck("/health")
    .WithReference(db)
    .WaitFor(db)
    .WithReference(rabbitmq)
    .WaitFor(rabbitmq);

builder.AddProject<Projects.CarWash_Generator>("generator")
    .WithReference(rabbitmq)
    .WaitFor(rabbitmq)
    .WaitFor(api);

builder.Build().Run();