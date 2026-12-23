import { Aspects, type App } from 'aws-cdk-lib';
import { AwsSolutionsChecks } from 'cdk-nag';
import { DOMAIN, PLATFORM, applyStandardTags, stackName } from './config';
import { AccessStack } from './stacks/access-stack';
import { ApiStack } from './stacks/api-stack';
import { DataStack } from './stacks/data-stack';
import { DnsStack } from './stacks/dns-stack';
import { IdentityStack } from './stacks/identity-stack';
import { SiteStack } from './stacks/site-stack';
import { UiStack } from './stacks/ui-stack';

export interface ForgePlatformStacks {
  readonly data: DataStack;
  readonly dns: DnsStack;
  readonly ui: UiStack;
  readonly site: SiteStack;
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
  const dns = new DnsStack(app, stackName('dns'), {
    env,
    stackName: stackName('dns'),
    description: 'Forge platform: pervaxis.io public DNS zone',
    terminationProtection: true,
  });
  const ui = new UiStack(app, stackName('ui'), {
    env,
    stackName: stackName('ui'),
    description: 'Forge platform: Launchpad UI hosting',
    zone: dns.zone,
    certificate: dns.certificate,
  });
  const site = new SiteStack(app, stackName('site'), {
    env,
    stackName: stackName('site'),
    description: 'Forge platform: pervaxis.io landing page',
    zone: dns.zone,
    certificate: dns.certificate,
  });
  const launchpadOrigin = `https://${ui.distribution.distributionDomainName}`;
  const launchpadCustomOrigin = `https://${DOMAIN.forge}`;
  const identity = new IdentityStack(app, stackName('identity'), {
    env,
    stackName: stackName('identity'),
    description: 'Forge platform: Launchpad sign-in (Cognito)',
    terminationProtection: true,
    launchpadOrigins: [launchpadOrigin, launchpadCustomOrigin],
  });
  const api = new ApiStack(app, stackName('api'), {
    env,
    stackName: stackName('api'),
    description: 'Forge platform: Forge API Lambda and HTTP API',
    databaseHost: data.databaseHost,
    databaseSecretArn: data.databaseSecretArn,
    launchpadOrigin,
    launchpadCustomOrigin,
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
  applyStandardTags(dns, 'dns');
  applyStandardTags(ui, 'ui');
  applyStandardTags(site, 'site');
  applyStandardTags(identity, 'identity');
  applyStandardTags(api, 'api');
  applyStandardTags(access, 'access');
  Aspects.of(app).add(new AwsSolutionsChecks({ verbose: true }));
  return { data, dns, ui, site, identity, api, access };
}
