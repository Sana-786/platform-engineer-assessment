variable "location" {
  type = string
}

variable "environment" {
  type = string
}

variable "resource_group_name" {
  type = string
}

variable "image_tag" {
  type    = string
  default = "v1"
}