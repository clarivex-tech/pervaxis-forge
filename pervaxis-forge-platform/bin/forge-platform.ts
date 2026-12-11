#!/usr/bin/env node
/**
 * Forge platform CDK app: the AWS account that runs Forge itself (docs/FORGE_PLATFORM_ACCOUNT_PLAN.md).
 * Deploy with scripts/deploy.ps1, which checks the AWS profile, runs the tests and asks before deploying.
 */
import { App } from 'aws-cdk-lib';
import { buildForgePlatform } from '../lib/forge-platform';

buildForgePlatform(new App());
