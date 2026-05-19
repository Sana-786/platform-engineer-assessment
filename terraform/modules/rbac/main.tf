# AcrPull Role
resource "azurerm_role_assignment" "acr_pull" {
  scope                = var.acr_id
  role_definition_name = "AcrPull"
  principal_id         = var.principal_id
}

# App Configuration Data Reader
resource "azurerm_role_assignment" "appconfig_reader" {
  scope                = var.appconfig_id
  role_definition_name = "App Configuration Data Reader"
  principal_id         = var.principal_id
}

# Azure Service Bus Data Owner
resource "azurerm_role_assignment" "servicebus_owner" {
  scope                = var.servicebus_id
  role_definition_name = "Azure Service Bus Data Owner"
  principal_id         = var.principal_id
}

# Key Vault Secrets User
resource "azurerm_role_assignment" "keyvault_secrets_user" {
  scope                = var.keyvault_id
  role_definition_name = "Key Vault Secrets User"
  principal_id         = var.principal_id
}