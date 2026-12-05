# OrderFlow on AWS (Terraform)

This module defines the production environment. It is validated with `terraform fmt -check` and `terraform validate` in CI, but it has **not been applied**: running it creates billable resources (NAT Gateway, RDS, ALB).

| File | What it creates |
| --- | --- |
| `network.tf` | VPC with public and private subnets in two AZs, an optional NAT Gateway and the security groups (CloudFront → ALB → API → databases) |
| `ecr.tf` | ECR repository for the API image, with immutable tags and scan on push |
| `ecs.tf` | ECS Fargate cluster, the API service (circuit breaker with rollback) and the one-off `migrator` task definition |
| `alb.tf` | ALB that only answers CloudFront: origin-facing prefix list plus a secret `X-Origin-Verify` header |
| `rds.tf` | RDS PostgreSQL 16 (operational) and RDS SQL Server Express (reporting), private and encrypted |
| `secrets.tf` | Generated passwords and Secrets Manager secrets for both connection strings and the JWT key |
| `frontend.tf` | Private S3 bucket with OAC and a CloudFront distribution that serves the SPA and routes `/api/*` and `/health/*` to the ALB |
| `github.tf` | GitHub OIDC provider and a deploy role limited to one repository and branch |
| `iam.tf` | ECS execution role (pulls images, reads secrets) and an empty task role |

## Usage

```bash
cd infra/terraform
cp terraform.tfvars.example terraform.tfvars
terraform init
terraform plan
terraform apply   # creates billable resources
```

After the first apply:

1. Add `AWS_DEPLOY_ROLE_ARN` (output `github_deploy_role_arn`) as a repository secret, and the other outputs as repository variables (see `.github/workflows/deploy.yml`).
2. Run the **Deploy** workflow. It pushes the image, runs the migrations as a one-off task, rolls out the service and publishes the SPA.

## Notes

- **One origin.** The SPA and the API share the CloudFront domain, so the browser never makes a cross-origin call and the API runs without CORS.
- **SPA fallback.** A CloudFront Function rewrites extensionless paths to `/index.html`. Custom error responses would also replace the API's 404 problem details.
- **Without a custom domain** CloudFront talks to the ALB over HTTP inside AWS. With a domain, add an ACM certificate, an HTTPS listener and `https-only` to the origin.
- **State.** The state holds the generated passwords: use the encrypted S3 backend in `versions.tf` for anything shared.
- **Reporting logins.** Both the API and the sync use the RDS master login. The hardening step is a read-only login for the API and a separate login for the sync.
