import { Aspects, type App } from 'aws-cdk-lib';
import { AwsSolutionsChecks } from 'cdk-nag';
import type { OnboardingInputs } from './config/inputs';
import { stackName } from './config/naming';
import { applyStandardTags } from './config/tags';
import { ChatStack } from './stacks/chat-stack';

export interface PressInfraStacks {
  readonly chat: ChatStack;
}

/**
 * Creates every Press Infra stack for one domain and environment, applies the standard tags and adds the cdk-nag
 * security checks (spec R11.2). Used by the CDK app and by the tests, so both see exactly the same stacks.
 */
export function buildPressInfra(app: App, inputs: OnboardingInputs): PressInfraStacks {
  const env = { account: inputs.account, region: inputs.region };

  const chatName = stackName(inputs, 'chat');
  const chat = new ChatStack(app, chatName, { env, stackName: chatName, inputs });
  applyStandardTags(chat, inputs, 'chat');

  Aspects.of(app).add(new AwsSolutionsChecks({ verbose: true }));
  return { chat };
}
