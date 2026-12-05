# ---------------------------------------------------------------------------
# General
# ---------------------------------------------------------------------------

variable "aws_region" {
  description = "Región de AWS donde se crea todo (CloudFront es global)."
  type        = string
  default     = "us-east-1"
}

variable "project" {
  description = "Prefijo de los nombres de los recursos."
  type        = string
  default     = "orderflow"

  validation {
    condition     = can(regex("^[a-z][a-z0-9-]{1,20}$", var.project))
    error_message = "Solo minúsculas, números y guiones (2 a 21 caracteres), empezando por una letra."
  }
}

variable "environment" {
  description = "Nombre del entorno (prod, staging...). Se agrega a los nombres y a las etiquetas."
  type        = string
  default     = "prod"

  validation {
    condition     = can(regex("^[a-z0-9]{2,10}$", var.environment))
    error_message = "Solo minúsculas y números (2 a 10 caracteres)."
  }
}

# ---------------------------------------------------------------------------
# Red
# ---------------------------------------------------------------------------

variable "vpc_cidr" {
  description = "Bloque CIDR de la VPC. Se divide en dos subredes públicas y dos privadas."
  type        = string
  default     = "10.20.0.0/16"

  validation {
    condition     = can(cidrnetmask(var.vpc_cidr))
    error_message = "Debe ser un bloque CIDR IPv4 válido."
  }
}

variable "enable_nat_gateway" {
  description = <<-EOT
    true: las tareas ECS corren en subredes privadas y salen a internet por un NAT Gateway
    (recomendado, ~32 USD/mes). false: corren en subredes públicas con IP pública, protegidas
    por su security group (más barato, para demos).
  EOT
  type        = bool
  default     = true
}

# ---------------------------------------------------------------------------
# API en ECS Fargate
# ---------------------------------------------------------------------------

variable "api_image_tag" {
  description = "Tag de la imagen de la API en ECR. Después del primer apply, el workflow de despliegue registra revisiones nuevas con el SHA del commit."
  type        = string
  default     = "initial"
}

variable "api_cpu" {
  description = "CPU de la tarea de la API en unidades de Fargate (1024 = 1 vCPU)."
  type        = number
  default     = 512

  validation {
    condition     = contains([256, 512, 1024, 2048, 4096], var.api_cpu)
    error_message = "Valores de Fargate: 256, 512, 1024, 2048 o 4096."
  }
}

variable "api_memory" {
  description = "Memoria de la tarea de la API en MiB (debe ser compatible con api_cpu)."
  type        = number
  default     = 1024
}

variable "api_desired_count" {
  description = "Instancias de la API. Con 2 o más, el sync de reporting sigue teniendo un solo escritor gracias a sp_getapplock."
  type        = number
  default     = 1

  validation {
    condition     = var.api_desired_count >= 1 && var.api_desired_count <= 10
    error_message = "Entre 1 y 10 instancias."
  }
}

variable "seed_demo_data" {
  description = "Si la tarea de migraciones carga los datos demo (solo actúa sobre una base vacía)."
  type        = bool
  default     = false
}

variable "log_retention_days" {
  description = "Días de retención de los logs en CloudWatch."
  type        = number
  default     = 30
}

# ---------------------------------------------------------------------------
# Bases de datos
# ---------------------------------------------------------------------------

variable "postgres_engine_version" {
  description = "Versión mayor de PostgreSQL en RDS (la misma que en desarrollo y en los tests)."
  type        = string
  default     = "16"
}

variable "postgres_instance_class" {
  description = "Clase de instancia de RDS PostgreSQL."
  type        = string
  default     = "db.t4g.micro"
}

variable "postgres_allocated_storage" {
  description = "Almacenamiento inicial de PostgreSQL en GiB (crece solo hasta 5 veces este valor)."
  type        = number
  default     = 20
}

variable "postgres_multi_az" {
  description = "PostgreSQL en Multi-AZ (failover automático; duplica el costo)."
  type        = bool
  default     = false
}

variable "sqlserver_instance_class" {
  description = "Clase de instancia de RDS SQL Server Express (base de reporting)."
  type        = string
  default     = "db.t3.small"
}

variable "deletion_protection" {
  description = "Protección contra borrado de las bases y snapshot final al destruir. Desactivar solo en entornos efímeros."
  type        = bool
  default     = true
}

# ---------------------------------------------------------------------------
# CI/CD
# ---------------------------------------------------------------------------

variable "github_repository" {
  description = "Repositorio de GitHub (owner/name) que puede desplegar con OIDC, sin claves de acceso."
  type        = string
  default     = "JoelJPerez/OrderFlow"

  validation {
    condition     = can(regex("^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$", var.github_repository))
    error_message = "Formato owner/name."
  }
}

variable "github_deploy_branch" {
  description = "Única rama desde la que el rol de GitHub puede desplegar."
  type        = string
  default     = "master"
}

variable "create_github_oidc_provider" {
  description = "Crear el proveedor OIDC de GitHub. false si la cuenta ya tiene uno (solo puede existir uno por cuenta)."
  type        = bool
  default     = true
}
