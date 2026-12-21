import { Aspects, type App } from 'aws-cdk-lib';
import type { ITable } from 'aws-cdk-lib/aws-dynamodb';
import { AwsSolutionsChecks } from 'cdk-nag';
import type { DatabaseOptions, FoundationOptions, OnboardingInputs } from './config/inputs';
import { stackName } from './config/naming';
import { applyStandardTags } from './config/tags';
import { ChatStack } from './stacks/chat-stack';
import { DatabaseStack } from './stacks/database-stack';
import { FoundationStack } from './stacks/foundation-stack';
import { HostingStack } from './stacks/hosting-stack';
import { IdentityStack } from './stacks/identity-stack';
import { IntegrationsStack } from './stacks/integrations-stack';

export interface PressInfraStacks {
  readonly hosting: HostingStack;
  readonly identity: IdentityStack;
  readonly chat: ChatStack;
  readonly foundation?: FoundationStack;
  readonly database?: DatabaseStack;
  readonly integrations?: IntegrationsStack;
}

/**
 * Creates every Press Infra stack for one domain and environment, applies the standard tags and adds the cdk-nag
 * security checks (spec R11.2). Used by the CDK app and by the tests, so both see exactly the same stacks.
 *
 * Order matters: Hosting configures the BFF Lambda with the usage table (Chat) and the database (Database), and
 * Identity registers the hosted UI address (Hosting) as a login return address.
 */
export function buildPressInfra(
  app: App,
  inputs: OnboardingInputs,
  foundationOptions?: FoundationOptions,
  databaseOptions?: DatabaseOptions,
  integrationsEnabled = false,
): PressInfraStacks {
  if (databaseOptions && inputs.environment !== 'dev') {
    throw new Error('Database is currently supported only in dev.');
  }
  const env = { account: inputs.account, region: inputs.region };

  const chatName = stackName(inputs, 'chat');
  const chat = new ChatStack(app, chatName, { env, stackName: chatName, inputs });
  applyStandardTags(chat, inputs, 'chat');

  const databaseName = stackName(inputs, 'database');
  const database = databaseOptions
    ? new DatabaseStack(app, databaseName, { env, stackName: databaseName, inputs, ...databaseOptions })
    : undefined;
  if (database) {
    applyStandardTags(database, inputs, 'database');
  }

  const hostingName = stackName(inputs, 'hosting');
  const hosting = new HostingStack(app, hostingName, {
    env,
    stackName: hostingName,
    inputs,
    usageTable: chat.usageTable as ITable,
    ...(database && { database: database.connection }),
  });
  applyStandardTags(hosting, inputs, 'hosting');

  const identityName = stackName(inputs, 'identity');
  const identity = new IdentityStack(app, identityName, { env, stackName: identityName, inputs, uiUrl: hosting.uiUrl });
  applyStandardTags(identity, inputs, 'identity');

  const foundationName = stackName(inputs, 'foundation');
  const foundation = foundationOptions
    ? new FoundationStack(app, foundationName, { env, stackName: foundationName, inputs, ...foundationOptions })
    : undefined;
  if (foundation) {
    applyStandardTags(foundation, inputs, 'foundation');
  }

  const integrationsName = stackName(inputs, 'integrations');
  const integrations = integrationsEnabled
    ? new IntegrationsStack(app, integrationsName, { env, stackName: integrationsName, inputs })
    : undefined;
  if (integrations) {
    applyStandardTags(integrations, inputs, 'integrations');
  }

  Aspects.of(app).add(new AwsSolutionsChecks({ verbose: true }));
  return { hosting, identity, chat, ...(foundation && { foundation }), ...(database && { database }), ...(integrations && { integrations }) };
}
