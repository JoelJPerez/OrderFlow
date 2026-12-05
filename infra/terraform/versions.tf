terraform {
  required_version = ">= 1.10"

  required_providers {
    aws = {
      source  = "hashicorp/aws"
      version = "~> 6.0"
    }
    random = {
      source  = "hashicorp/random"
      version = "~> 3.7"
    }
  }

  # Estado local por defecto. Para trabajar en equipo o desde CI, un backend S3 con bloqueo
  # nativo (use_lockfile) y cifrado; el estado contiene las contraseñas generadas.
  #
  # backend "s3" {
  #   bucket       = "orderflow-terraform-state"
  #   key          = "orderflow/terraform.tfstate"
  #   region       = "us-east-1"
  #   encrypt      = true
  #   use_lockfile = true
  # }
}

provider "aws" {
  region = var.aws_region

  default_tags {
    tags = {
      Project     = "OrderFlow"
      Environment = var.environment
      ManagedBy   = "Terraform"
    }
  }
}
