using ClearDrive.Core.Interfaces;
using ClearDrive.Infrastructure.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;

// Independent ClearDrive background worker foundation.
// Scheduled cleanup execution and Windows Task Scheduler integration are disabled in Phase 1.
var services = new ServiceCollection();
services.AddClearDriveInfrastructure();

using ServiceProvider serviceProvider = services.BuildServiceProvider();
IPlatformInfoProvider platformInfo = serviceProvider.GetRequiredService<IPlatformInfoProvider>();
ICleanupCategoryCatalog categoryCatalog = serviceProvider.GetRequiredService<ICleanupCategoryCatalog>();

Console.WriteLine("ClearDrive Worker initialized.");
Console.WriteLine("Cleanup execution is disabled in Phase 1.");
Console.WriteLine($"Version:  {platformInfo.ApplicationVersion}");
Console.WriteLine($"Runtime:  {platformInfo.RuntimeDescription} ({platformInfo.ProcessArchitecture})");
Console.WriteLine($"Catalog:  {categoryCatalog.GetAllCategories().Count} cleanup categories registered (read-only metadata).");
Console.WriteLine("Exiting safely without performing filesystem modifications.");

return 0;
