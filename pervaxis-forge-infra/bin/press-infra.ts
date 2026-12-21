#!/usr/bin/env node
/**
 * Press Infra CDK app. Inputs come from CDK context, for example:
 *   cdk deploy --all -c account=123456789012 -c domain=loanlytic -c environment=dev \
 *     -c owner=ops@clarivex.tech -c costCenter=CLV-LOAN
 * Use scripts/deploy.ps1, which also checks the AWS profile, runs the tests and asks before deploying.
 */
import { App } from 'aws-cdk-lib';
import {
  InputValidationError,
  parseDatabaseCidrs,
  parseDatabaseOptIn,
  parseDatabasePublicAccess,
  parseFoundationOptions,
  parseInputs,
  parseIntegrationsOptIn,
} from '../lib/config/inputs';
import { buildPressInfra } from '../lib/press-infra';

const app = new App();
try {
  const inputs = parseInputs((key) => app.node.tryGetContext(key));
  const foundation = parseFoundationOptions((key) => app.node.tryGetContext(key));
  const database = parseDatabaseOptIn(app.node.tryGetContext('database'), inputs.environment);
  const cidrs = app.node.tryGetContext('databaseCidrs');
  if (!database && cidrs !== undefined) {
    throw new InputValidationError(['databaseCidrs requires database=true.']);
  }
  const publicAccess = parseDatabasePublicAccess(app.node.tryGetContext('databasePublicAccess'), database);
  const integrations = parseIntegrationsOptIn(app.node.tryGetContext('integrations'));
  buildPressInfra(app, inputs, foundation,
    database ? { allowedSourceCidrs: parseDatabaseCidrs(cidrs), publicAccess } : undefined, integrations);
} catch (error) {
  if (error instanceof InputValidationError) {
    console.error(error.message);
    process.exit(1);
  }
  throw error;
}
