// infrastructure/Program.cs
using Pulumi;
using Pulumi.Aws.DynamoDB;
using Pulumi.Aws.DynamoDB.Inputs;
using System.Collections.Generic;

return await Deployment.RunAsync(() =>
{
    // DynamoDB Tables
    var projectsTable = new Table("projects-table", new TableArgs
    {
        Name = "Projects",
        BillingMode = "PAY_PER_REQUEST",
        Attributes = new[]
        {
            new TableAttributeArgs
            {
                Name = "Id",
                Type = "S"
            }
        },
        HashKey = "Id",
        Tags = new Dictionary<string, string>
        {
            ["Environment"] = "Development",
            ["Project"] = "ProjectManagement"
        }
    });

    var usersTable = new Table("users-table", new TableArgs
    {
        Name = "Users",
        BillingMode = "PAY_PER_REQUEST",
        Attributes = new[]
        {
            new TableAttributeArgs
            {
                Name = "Id",
                Type = "S"
            },
            new TableAttributeArgs
            {
                Name = "Username",
                Type = "S"
            }
        },
        HashKey = "Id",
        GlobalSecondaryIndexes = new[]
        {
            new TableGlobalSecondaryIndexArgs
            {
                Name = "UsernameIndex",
                HashKey = "Username",
                ProjectionType = "ALL"
            }
        },
        Tags = new Dictionary<string, string>
        {
            ["Environment"] = "Development",
            ["Project"] = "ProjectManagement"
        }
    });

    return new Dictionary<string, object?>
    {
        ["projectsTableName"] = projectsTable.Name,
        ["usersTableName"] = usersTable.Name
    };
});