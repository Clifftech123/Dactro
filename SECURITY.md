# Security

Only the development branch main is maintained. There are no supported production releases.

Use GitHub private vulnerability reporting if available. Otherwise open a blank issue titled “Private contact requested” and tag @Clifftech123. Wait for a private channel before sharing details. Include the affected revision, potential impact and a minimal synthetic reproduction.

Keep keys, temporary tokens, account identifiers, private endpoints, presigned URLs and object contents out of reports. If a real credential was exposed, revoke or rotate it promptly and review account activity.

Prefer short-lived workload roles and least privilege. The default S3 registration uses normal AWS SDK resolution and can contact real AWS. Use the offline sample for evaluation. Read the [operational boundaries](docs/architecture.md) before connecting an account.
