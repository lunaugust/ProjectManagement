using Amazon.DynamoDBv2;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ProjectManagement.Domain.Repositories;
using ProjectManagement.Domain.Services;
using ProjectManagement.Infrastructure.Repositories;
using ProjectManagement.Infrastructure.Services;

namespace ProjectManagement.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            // DynamoDB
            services.AddSingleton<IAmazonDynamoDB>(provider =>
            {
                var config = new AmazonDynamoDBConfig();

                if (!string.IsNullOrEmpty(configuration["DynamoDB:ServiceUrl"]))
                {
                    config.ServiceURL = configuration["DynamoDB:ServiceUrl"];
                }

                return new AmazonDynamoDBClient(config);
            });

            // Repositories
            services.AddScoped<IProjectRepository, DynamoDbProjectRepository>();
            services.AddScoped<IUserRepository, DynamoDbUserRepository>();

            // Services
            services.AddScoped<IAuthService, AuthService>();

            return services;
        }
    }
}
