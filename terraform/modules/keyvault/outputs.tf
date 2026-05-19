output "id" {
  value = azurerm_key_vault.kv.id
}

output "name" {
  value = azurerm_key_vault.kv.name
}

output "vault_uri" {
  value = azurerm_key_vault.kv.vault_uri
}

output "sb_secret_uri" {
  value = azurerm_key_vault_secret.servicebus_connection.versionless_id
}

output "ai_secret_uri" {
  value = azurerm_key_vault_secret.appinsights_connection.versionless_id
}