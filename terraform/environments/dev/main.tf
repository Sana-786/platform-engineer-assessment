data "azurerm_client_config" "current" {}

module "resource_group" {
  source   = "../../modules/resource-group"
  name     = var.resource_group_name
  location = var.location
}

module "monitoring" {
  source              = "../../modules/monitoring"
  location            = module.resource_group.location
  resource_group_name = module.resource_group.name

  log_analytics_name = "law-dotnet-dev"
  app_insights_name  = "appi-dotnet-dev"
}

module "identity" {
  source = "../../modules/identity"

  identity_name       = "id-dotnet-dev"
  location            = module.resource_group.location
  resource_group_name = module.resource_group.name
}

module "acr" {
  source              = "../../modules/acr"
  name                = "acrdotnetdev"
  location            = module.resource_group.location
  resource_group_name = module.resource_group.name
}

module "servicebus" {
  source              = "../../modules/servicebus"
  namespace_name      = "sb-dotnet-dev"
  queue_name          = "workqueue"
  location            = module.resource_group.location
  resource_group_name = module.resource_group.name
}

module "keyvault" {
  source              = "../../modules/keyvault"
  name                = "kv-dotnet-dev-001"
  location            = module.resource_group.location
  resource_group_name = module.resource_group.name

  tenant_id = data.azurerm_client_config.current.tenant_id

  servicebus_connection_string  = module.servicebus.primary_connection_string
  appinsights_connection_string = module.monitoring.app_insights_connection_string

  depends_on = [
    module.servicebus,
    module.monitoring
  ]
}

module "appconfig" {
  source = "../../modules/appconfig"

  name                  = "appconfdotnetdev"
  location              = module.resource_group.location
  resource_group_name   = module.resource_group.name
  public_network_access = "Enabled"

  servicebus_namespace = module.servicebus.namespace_name
  queue_name           = module.servicebus.queue_name

  sb_secret_uri = module.keyvault.sb_secret_uri
  ai_secret_uri = module.keyvault.ai_secret_uri

  depends_on = [
    module.keyvault
  ]
}

module "rbac" {
  source = "../../modules/rbac"

  principal_id = module.identity.principal_id

  acr_id        = module.acr.acr_id
  keyvault_id   = module.keyvault.id
  appconfig_id  = module.appconfig.id
  servicebus_id = module.servicebus.namespace_id

  depends_on = [
    module.acr,
    module.keyvault,
    module.appconfig,
    module.servicebus
  ]
}

module "container_app_env" {
  source                     = "../../modules/container-app-env"
  name                       = "aca-env-dev"
  location                   = module.resource_group.location
  resource_group_name        = module.resource_group.name
  log_analytics_workspace_id = module.monitoring.workspace_id
}


module "container_app" {

  source = "../../modules/container-app"

  name                = "aca-dotnet-api-dev"
  location            = module.resource_group.location
  resource_group_name = module.resource_group.name

  environment_id = module.container_app_env.id

  image            = "${module.acr.login_server}/webapplication1:${var.image_tag}"
  acr_login_server = module.acr.login_server
  acr_id           = module.acr.id

  identity_id        = module.identity.id
  identity_principal = module.identity.principal_id

  user_assigned_identity_client_id = module.identity.client_id

  appconfig_endpoint = module.appconfig.endpoint

  servicebus_queue_name        = module.servicebus.queue_name
  servicebus_namespace         = module.servicebus.namespace_name
  servicebus_connection_string = module.servicebus.primary_connection_string

  depends_on = [
    module.rbac
  ]
}