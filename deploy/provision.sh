#!/usr/bin/env bash
# One-time creation of a NEW paid environment. Run from a trusted Bash terminal.
set -euo pipefail
set +x
: "${SUBSCRIPTION:?Set Azure SUBSCRIPTION ID}" "${REGION:?Set REGION}" "${APP:?Set globally unique APP}" "${REPO:?Set REPO to owner/name}"
[[ "$APP" =~ ^[a-z][a-z0-9-]{3,38}[a-z0-9]$ && "$REPO" =~ ^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$ ]] || exit 2
for tool in gh az openssl sqlcmd; do command -v "$tool" >/dev/null; done
: "${SETUP_IP:?Set SETUP_IP to this terminal network public IPv4 address}"
[[ "$SETUP_IP" =~ ^[0-9]+\.[0-9]+\.[0-9]+\.[0-9]+$ && "$SETUP_IP" != 0.0.0.0 ]] || exit 2
gh repo view "$REPO" --json nameWithOwner >/dev/null
az account set --subscription "$SUBSCRIPTION"
tenant=$(az account show --query tenantId -o tsv)
group="$APP-rg"
sql="$APP-sql"
[[ "$(az group exists -n "$group")" == false ]] || { echo 'Group exists. Review it before proceeding.'; exit 1; }
echo "Create Linux B1 App Service and Basic Azure SQL in $REGION for $REPO on subscription $SUBSCRIPTION."
read -rp 'Type CREATE to accept ongoing Azure charges: ' confirm
[[ "$confirm" == CREATE ]] || exit 1
read -rsp 'New SQL administrator password (save in your password manager): ' sqlpass
echo
[[ "$sqlpass" =~ ^[a-zA-Z0-9@%_!+-]{16,100}$ ]] || { echo 'Use 16-100 characters including upper/lowercase, digits and @%_!+-'; exit 1; }
read -rp 'First RestaurantHub admin email: ' email
read -rsp 'First RestaurantHub admin password: ' password
echo
[[ "$email" == *@*.* && ${#password} -ge 12 && "$password" =~ [A-Z] && "$password" =~ [a-z] && "$password" =~ [0-9] && "$password" =~ [^a-zA-Z0-9] ]] || exit 1
az group create -n "$group" -l "$REGION" -o none
az appservice plan create -g "$group" -n "$APP-plan" --sku B1 --is-linux -o none
az webapp create -g "$group" -p "$APP-plan" -n "$APP" --runtime 'DOTNETCORE:10.0' -o none
web=(-g "$group" -n "$APP")
az webapp update "${web[@]}" --https-only true -o none
az webapp config set "${web[@]}" --always-on true --ftps-state Disabled --startup-file 'cd /home/site/wwwroot && chmod +x RestaurantHub.API && ./RestaurantHub.API --urls http://0.0.0.0:${PORT:-8080}' -o none
az sql server create -g "$group" -n "$sql" -l "$REGION" --admin-user rhowner --admin-password "$sqlpass" --minimal-tls-version 1.2 -o none
az sql db create -g "$group" -s "$sql" -n RestaurantHub --service-objective Basic --backup-storage-redundancy Local -o none
host=$(az sql server show -g "$group" -n "$sql" --query fullyQualifiedDomainName -o tsv)
ips=$(az webapp show "${web[@]}" --query outboundIpAddresses -o tsv)
for ip in ${ips//,/ }; do
  az sql server firewall-rule create -g "$group" -s "$sql" -n "web-${ip//./-}" --start-ip-address "$ip" --end-ip-address "$ip" -o none
done
az sql server firewall-rule create -g "$group" -s "$sql" -n bootstrap --start-ip-address "$SETUP_IP" --end-ip-address "$SETUP_IP" -o none
close_setup() { az sql server firewall-rule delete -g "$group" -s "$sql" -n bootstrap -o none; }
trap close_setup EXIT
app_pass="Aa9!$(openssl rand -hex 24)"
for attempt in {1..30}; do
  if SQLCMDPASSWORD="$sqlpass" sqlcmd -S "tcp:$host,1433" -d RestaurantHub -U rhowner -N -b -l 10 <<SQL
SET XACT_ABORT ON;
BEGIN TRANSACTION;
CREATE USER [rhapp] WITH PASSWORD = '$app_pass';
ALTER ROLE db_datareader ADD MEMBER [rhapp];
ALTER ROLE db_datawriter ADD MEMBER [rhapp];
ALTER ROLE db_ddladmin ADD MEMBER [rhapp];
COMMIT;
SQL
  then break; fi
  if [[ $attempt == 30 ]]; then exit 1; fi
  sleep 10
done
close_setup
trap - EXIT
az webapp config appsettings set "${web[@]}" --settings ASPNETCORE_ENVIRONMENT=Production Database__ApplyMigrations=true \
  "ConnectionStrings__DefaultConnection=Server=tcp:$host,1433;Initial Catalog=RestaurantHub;User ID=rhapp;Password=$app_pass;Encrypt=True;TrustServerCertificate=False" \
  Jwt__Issuer=RestaurantHub Jwt__Audience=RestaurantHub.Client "Jwt__Key=$(openssl rand -base64 48)" \
  "BootstrapAdmin__Email=$email" "BootstrapAdmin__Password=$password" -o none
unset password sqlpass app_pass
scope=$(az webapp show "${web[@]}" --query id -o tsv)
az identity create -g "$group" -n "$APP-actions" -o none
client=$(az identity show -g "$group" -n "$APP-actions" --query clientId -o tsv)
principal=$(az identity show -g "$group" -n "$APP-actions" --query principalId -o tsv)
az role assignment create --assignee-object-id "$principal" --assignee-principal-type ServicePrincipal --role 'Website Contributor' --scope "$scope" -o none
az identity federated-credential create -g "$group" --identity-name "$APP-actions" -n github --issuer https://token.actions.githubusercontent.com --subject "repo:$REPO:environment:production" --audiences api://AzureADTokenExchange -o none
gh api -X PUT "repos/$REPO/environments/production" --silent
for key in AZURE_CLIENT_ID AZURE_TENANT_ID AZURE_SUBSCRIPTION_ID AZURE_WEBAPP_NAME AZURE_RESOURCE_GROUP; do
  case "$key" in
    AZURE_CLIENT_ID) value=$client ;;
    AZURE_TENANT_ID) value=$tenant ;;
    AZURE_SUBSCRIPTION_ID) value=$SUBSCRIPTION ;;
    AZURE_WEBAPP_NAME) value=$APP ;;
    AZURE_RESOURCE_GROUP) value=$group ;;
  esac
  gh variable set "$key" --repo "$REPO" --env production --body "$value"
done
az webapp show "${web[@]}" --query defaultHostName -o tsv
echo 'After first successful startup remove both BootstrapAdmin settings. See deploy/README.md.'
