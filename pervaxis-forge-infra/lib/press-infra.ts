import { Aspects, type App } from 'aws-cdk-lib';
import { AwsSolutionsChecks } from 'cdk-nag';
import type { OnboardingInputs } from './config/inputs';
import { stackName } from './config/naming';
import { applyStandardTags } from './config/tags';
import { ChatStack } from './stacks/chat-stack';
import { HostingStack } from './stacks/hosting-stack';
import { IdentityStack } from './stacks/identity-stack';

export interface PressInfraStacks {
  readonly hosting: HostingStack;
  readonly identity: IdentityStack;
  readonly chat: ChatStack;
}

/**
 * Creates every Press Infra stack for one domain and environment, applies the standard tags and adds the cdk-nag
 * security checks (spec R11.2). Used by the CDK app and by the tests, so both see exactly the same stacks.
 */
export function buildPressInfra(app: App, inputs: OnboardingInputs): PressInfraStacks {
  const env = { account: inputs.account, region: inputs.region };

  const hostingName = stackName(inputs, 'hosting');
  const hosting = new HostingStack(app, hostingName, { env, stackName: hostingName, inputs });
  applyStandardTags(hosting, inputs, 'hosting');

  const identityName = stackName(inputs, 'identity');
  const identity = new IdentityStack(app, identityName, { env, stackName: identityName, inputs, uiUrl: hosting.uiUrl });
  applyStandardTags(identity, inputs, 'identity');

  const chatName = stackName(inputs, 'chat');
  const chat = new ChatStack(app, chatName, { env, stackName: chatName, inputs });
  applyStandardTags(chat, inputs, 'chat');

  Aspects.of(app).add(new AwsSolutionsChecks({ verbose: true }));
  return { hosting, identity, chat };
}
