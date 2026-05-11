using BobsBookstoreClassic.Data;
using Bookstore.Common;
using Microsoft.Extensions.Logging;
using NLog;
using NLog.AWS.Logger;
using NLog.Config;
using NLog.Extensions.Logging;
using NLog.Targets;

namespace Bookstore.Web
{
    public static class LoggingSetup
    {
        public static void ConfigureLogging(ILoggingBuilder loggingBuilder)
        {
            var config = new LoggingConfiguration();

            Target loggingTarget;

            if (BookstoreConfiguration.GetSetting("Services/LoggingService") == "aws")
            {
                loggingTarget = new AWSTarget { LogGroup = Constants.AppName };
            }
            else
            {
                loggingTarget = new DebuggerTarget();
            }

            config.AddTarget("logging", loggingTarget);
            config.LoggingRules.Add(new LoggingRule("*", NLog.LogLevel.Info, loggingTarget));

            LogManager.Configuration = config;

            loggingBuilder.ClearProviders();
            loggingBuilder.AddNLog(config);
        }
    }
}
