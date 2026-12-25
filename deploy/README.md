# RestaurantHub deployment

React is served from the API's wwwroot. The public origin supplies the QR link and /api. The self-contained Linux x64 package includes .NET 11. It needs an Azure Linux App Service with current native runtime libraries, HTTPS and Azure SQL. No local records or development credentials are copied.

## New environment

Use a private GitHub repository with Actions enabled. Restrict its production environment to main and protect that branch. Configure required reviewers where supported. The role attached to the deployment identity is Website Contributor scoped to one app. Only trusted users should be able to deploy code or modify the workflow.

The one-time Bash script creates billable B1 Linux hosting and Basic SQL, a managed identity for GitHub OIDC, the database login and production settings. It needs an authorized Azure CLI session with resource creation and role assignment access, GitHub CLI repository administration access, openssl and ODBC sqlcmd 18. Run from a trusted terminal with command tracing disabled. The SQL password must be unique and contain upper and lower case, digits and a symbol. The script prompts privately. The local IP is temporarily allowed for database initialization. If interrupted, verify the bootstrap firewall rule has been removed. Do not rerun over an existing group. Partial resources may still incur charges.

    az login
    gh auth login
    export REPO='OWNER/REPOSITORY'
    export SUBSCRIPTION='SUBSCRIPTION-ID'
    export APP='unique-app-name'
    export REGION='chosen-region'
    export SETUP_IP='your-public-ipv4'
    bash deploy/provision.sh

Review the production environment branch restrictions before pushing main. Push the code to the authorized empty repository. If main already exists, use a pull request. After successful startup, sign in with the initial administrator and remove the two temporary settings.

    az webapp config appsettings delete -g "$APP-rg" -n "$APP" --setting-names BootstrapAdmin__Email BootstrapAdmin__Password -o none

## Existing environment

Skip provisioning. Supply the production environment variables AZURE_CLIENT_ID, AZURE_TENANT_ID, AZURE_SUBSCRIPTION_ID and AZURE_WEBAPP_NAME. Optionally supply AZURE_RESOURCE_GROUP if the App Service is not in a resource group named `<AZURE_WEBAPP_NAME>-rg`. The Azure federated credential subject must be repo:OWNER/REPOSITORY:environment:production with the exact owner and repository casing. Grant that identity Website Contributor on the web app. The deployment workflow discovers the resource group automatically when AZURE_RESOURCE_GROUP is unset, sets the Linux startup command and checks that the required database and JWT settings exist before publishing. Configure those values in Azure App Service or Key Vault; set a strong, stable, random Base64 Jwt__Key of at least 32 decoded bytes. Permit the app's outbound addresses in SQL and recheck them after plan changes.

Database__ApplyMigrations=true applies EF migrations before role seeding. Use a dedicated database. The contained app account needs read, write and schema change privileges for this mode. For separately managed migrations, apply them before release and disable the switch. Back up existing data and review each schema change before approving a release.

## Verification and recovery

Pull requests run the client checks, Linux publish and a disposable SQL Server test. Pushes and manual runs on main deploy the verified ZIP and check revision.txt, /health/ready and /login. Check the GitHub Actions summary for the URL. Verify a real QR link and an order after first deployment. Docker is needed to run deploy/smoke.sh locally on Linux.

For a failed release inspect App Service logs and database connectivity. A failed verification marks the run failed and does not automatically undo changes. Revert the offending commit through main after checking database compatibility. Recover incompatible database changes from a verified backup or use a forward migration. The production database starts empty.
