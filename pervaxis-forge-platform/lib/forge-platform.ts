import { Aspects, type App } from 'aws-cdk-lib';
import { AwsSolutionsChecks } from 'cdk-nag';
import { PLATFORM, applyStandardTags, stackName } from './config';
import { AccessStack } from './stacks/access-stack';
import { ApiStack } from './stacks/api-stack';
import { DataStack } from './stacks/data-stack';
import { IdentityStack } from './stacks/identity-stack';
import { UiStack } from './stacks/ui-stack';

export interface ForgePlatformStacks {
  readonly data: DataStack;
  readonly ui: UiStack;
  readonly identity: IdentityStack;
  readonly api: ApiStack;
  readonly access: AccessStack;
}

/** Creates every Forge platform stack, applies the standard tags and adds the cdk-nag checks. Used by the app and tests. */
export function buildForgePlatform(app: App): ForgePlatformStacks {
  const env = { account: PLATFORM.account, region: PLATFORM.region };

  const data = new DataStack(app, stackName('data'), {
    env,
    stackName: stackName('data'),
    description: 'Forge platform: network and PostgreSQL database',
    terminationProtection: true,
  });
  const ui = new UiStack(app, stackName('ui'), {
    env,
    stackName: stackName('ui'),
    description: 'Forge platform: Launchpad UI hosting',
  });
  const launchpadOrigin = `https://${ui.distribution.distributionDomainName}`;
  const identity = new IdentityStack(app, stackName('identity'), {
    env,
    stackName: stackName('identity'),
    description: 'Forge platform: Launchpad sign-in (Cognito)',
    terminationProtection: true,
    launchpadOrigin,
  });
  const api = new ApiStack(app, stackName('api'), {
    env,
    stackName: stackName('api'),
    description: 'Forge platform: Forge API Lambda and HTTP API',
    databaseHost: data.databaseHost,
    databaseSecretArn: data.databaseSecretArn,
    launchpadOrigin,
    issuer: identity.issuer,
    launchpadClientId: identity.launchpadClient.userPoolClientId,
  });
  const access = new AccessStack(app, stackName('access'), {
    env,
    stackName: stackName('access'),
    description: 'Forge platform: GitHub OIDC deploy access',
    apiFunction: api.function,
    launchpadBucket: ui.bucket,
    launchpadDistribution: ui.distribution,
    databaseSecretArn: data.databaseSecretArn,
    apiKey: api.apiKey,
  });

  applyStandardTags(data, 'data');
  applyStandardTags(ui, 'ui');
  applyStandardTags(identity, 'identity');
  applyStandardTags(api, 'api');
  applyStandardTags(access, 'access');
  Aspects.of(app).add(new AwsSolutionsChecks({ verbose: true }));
  return { data, ui, identity, api, access };
}
