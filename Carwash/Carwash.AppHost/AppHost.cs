using Google.Protobuf.WellKnownTypes;

var builder = DistributedApplication.CreateBuilder(args);

const string dbName = "carwash";

var password = builder.AddParameter("SqlServerPassword", true);

var natsLogin = builder.AddParameter("NatsLogin");
var natsPassword = builder.AddParameter("NatsPassword", true);
var natsStream = builder.AddParameter("NatsStreamName");
var natsSubject = builder.AddParameter("NatsSubjectName");
var natsConsumer = builder.AddParameter("NatsConsumerName");

var batchSize = builder.AddParameter("GeneratorBatchSize");
var payloadLimit = builder.AddParameter("GeneratorPayloadLimit");
var waitTime = builder.AddParameter("GeneratorWaitTime");

var carwashDb = builder.AddSqlServer("sqlserver", password: password)
    .AddDatabase(dbName);

var nats = builder.AddNats("carwash-nats", userName: natsLogin, password: natsPassword)
    .WithJetStream();

var api = builder.AddProject<Projects.Carwash_Api>("carwash-api")
    .WithReference(carwashDb, "SqlServer")
    .WithReference(nats)
    .WithEnvironment("Nats__StreamName", natsStream)
    .WithEnvironment("Nats__SubjectName", natsSubject)
    .WithEnvironment("Nats__ConsumerName", natsConsumer)
    .WaitFor(carwashDb)
    .WaitFor(nats);

builder.AddProject<Projects.Carwash_Generator_Nats>("carwash-generator-nats")
    .WithReference(nats)
    .WithEnvironment("Nats__StreamName", natsStream)
    .WithEnvironment("Nats__SubjectName", natsSubject)
    .WithEnvironment("Generator__BatchSize", batchSize)
    .WithEnvironment("Generator__PayloadLimit", payloadLimit)
    .WithEnvironment("Generator__WaitTime", waitTime)
    .WaitFor(nats)
    .WaitFor(api);

builder.Build().Run();
