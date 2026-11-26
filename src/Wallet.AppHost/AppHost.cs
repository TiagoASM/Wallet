var builder = DistributedApplication.CreateBuilder(args);

// ng serve does not read a PORT variable, so the dev server keeps its fixed port.
builder.AddJavaScriptApp("wallet-web", "../Web/wallet-web", "start")
    .WithHttpEndpoint(port: 4200, isProxied: false)
    .WithExternalHttpEndpoints();

builder.Build().Run();
