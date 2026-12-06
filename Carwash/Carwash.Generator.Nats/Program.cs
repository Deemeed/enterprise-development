using Carwash.Generator;
using Carwash.Generator.Nats.Infrastructure;
using Carwash.Generator.Nats.Options;
using Carwash.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddNatsClient("carwash-nats");

builder.Services.AddOptions<NatsProducerOptions>()
    .BindConfiguration(NatsProducerOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddGeneratorServices<CarwashNatsProducer>();

var app = builder.Build();

app.MapDefaultEndpoints();
app.UseGeneratorServices();

app.Run();
