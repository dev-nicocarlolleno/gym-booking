# 13. Azure free-tier hosting; background jobs off by default

**Status:** Accepted

## Context

The app will be hosted on Azure free tiers only: the Azure SQL Database free offer, the
Container Apps free grant and Static Web Apps Free. The Azure SQL free offer has a monthly
compute allowance and pauses when idle. A job that polls the database every few minutes would
keep it awake and use the allowance up.

## Decision

Every background job (outbox processor, no-show marker, reminder scheduler) has an `Enabled`
switch in `BackgroundJobs` configuration, and every switch defaults to `false`. The job code is
kept to show how it is built. A test checks the shipped configuration keeps all jobs off.
The Azure SQL free database is set to pause when the allowance runs out, never to bill.

## Consequences

- Hosting stays at no cost.
- With the outbox processor off, domain event side effects (such as notifications) do not run in
  the hosted demo. That is stated in the README.
