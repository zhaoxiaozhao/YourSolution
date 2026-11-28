using Microsoft.Extensions.Hosting;
using YourSolution.Billing.Worker;

using var host = BillingWorkerHost.Build(args);
await host.RunAsync();
