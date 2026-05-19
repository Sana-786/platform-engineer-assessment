resource "azurerm_app_configuration" "appconf" {
  name                = var.name
  resource_group_name = var.resource_group_name
  location            = var.location

  sku = "standard"

  public_network_access = var.public_network_access
}

# Service Bus Namespace
resource "azurerm_app_configuration_key" "servicebus_namespace" {
  configuration_store_id = azurerm_app_configuration.appconf.id

  key   = "ServiceBus:FullyQualifiedNamespace"
  value = "${var.servicebus_namespace}.servicebus.windows.net"

  depends_on = [
    azurerm_app_configuration.appconf
  ]
}

# Queue Name
resource "azurerm_app_configuration_key" "queue_name" {
  configuration_store_id = azurerm_app_configuration.appconf.id

  key   = "ServiceBus:QueueName"
  value = var.queue_name

  depends_on = [
    azurerm_app_configuration.appconf
  ]
}

# Service Bus Connection String (Key Vault Reference)
resource "azurerm_app_configuration_key" "servicebus_connection" {
  configuration_store_id = azurerm_app_configuration.appconf.id

  key  = "ServiceBus:ConnectionString"
  type = "vault"

  vault_key_reference = var.sb_secret_uri

  depends_on = [
    azurerm_app_configuration.appconf
  ]
}

# Application Insights Connection String (Key Vault Reference)
resource "azurerm_app_configuration_key" "appinsights_connection" {
  configuration_store_id = azurerm_app_configuration.appconf.id

  key  = "ApplicationInsights:ConnectionString"
  type = "vault"

  vault_key_reference = var.ai_secret_uri

  depends_on = [
    azurerm_app_configuration.appconf
  ]
}

# Sentinel Key (Used for refresh trigger)
resource "azurerm_app_configuration_key" "sentinel" {
  configuration_store_id = azurerm_app_configuration.appconf.id

  key   = "WebApplication1:Sentinel"
  value = "v1"

  depends_on = [
    azurerm_app_configuration.appconf
  ]
}