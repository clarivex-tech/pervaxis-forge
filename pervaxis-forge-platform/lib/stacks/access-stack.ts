import { CfnOutput, Duration, Stack, type StackProps } from 'aws-cdk-lib';
import { OidcProviderNative, PolicyStatement, Role, WebIdentityPrincipal } from 'aws-cdk-lib/aws-iam';
import type { IFunction } from 'aws-cdk-lib/aws-lambda';
import type { IBucket } from 'aws-cdk-lib/aws-s3';
import type { IDistribution } from 'aws-cdk-lib/aws-cloudfront';
import type { ISecret } from 'aws-cdk-lib/aws-secretsmanager';
import { NagSuppressions } from 'cdk-nag';
import type { Construct } from 'constructs';
import { ACCOUNT_BOOTSTRAP, PLATFORM } from '../config';

export interface AccessStackProps extends StackProps {
  readonly apiFunction: IFunction;
  readonly launchpadBucket: IBucket;
  readonly launchpadDistribution: IDistribution;
  readonly databaseSecretArn: string;
  /** The UI build embeds the API key, and the smoke test calls the API with it. */
  readonly apiKey: ISecret;
}

/**
 * GitHub deploy access (plan F8): the forge-deploy and launchpad-deploy workflows sign in with OIDC, no stored keys.
 * Only runs of this repository in the GitHub environment `forge-platform` can assume the role.
 */
export class AccessStack extends Stack {
  constructor(scope: Construct, id: string, props: AccessStackProps) {
    super(scope, id, props);

    const provider = new OidcProviderNative(this, 'GitHubOidc', {
      url: 'https://token.actions.githubusercontent.com',
      clientIds: ['sts.amazonaws.com'],
    });

    const { owner, repository, environment } = PLATFORM.github;
    const role = new Role(this, 'DeployRole', {
      roleName: `${PLATFORM.prefix}-deploy`,
      description: 'Assumed by the Forge deploy workflows: update the API code, upload the UI, run migrations.',
      assumedBy: new WebIdentityPrincipal(provider.oidcProviderArn, {
        StringEquals: {
          'token.actions.githubusercontent.com:aud': 'sts.amazonaws.com',
          'token.actions.githubusercontent.com:sub': `repo:${owner}/${repository}:environment:${environment}`,
        },
      }),
    });

    // API code and settings check.
    role.addToPolicy(new PolicyStatement({
      actions: ['lambda:UpdateFunctionCode', 'lambda:GetFunction', 'lambda:GetFunctionConfiguration'],
      resources: [props.apiFunction.functionArn],
    }));
    // UI upload.
    props.launchpadBucket.grantReadWrite(role);
    props.launchpadBucket.grantDelete(role);
    role.addToPolicy(new PolicyStatement({
      actions: ['cloudfront:CreateInvalidation', 'cloudfront:GetInvalidation'],
      resources: [`arn:aws:cloudfront::${this.account}:distribution/${props.launchpadDistribution.distributionId}`],
    }));
    // Database migrations from the runner read the current password.
    role.addToPolicy(new PolicyStatement({
      actions: ['secretsmanager:GetSecretValue'],
      resources: [props.databaseSecretArn],
    }));
    props.apiKey.grantRead(role);
    // Read the stack outputs (API URL, bucket, distribution).
    role.addToPolicy(new PolicyStatement({
      actions: ['cloudformation:DescribeStacks'],
      resources: [`arn:aws:cloudformation:${this.region}:${this.account}:stack/PervaxisForge-*/*`],
    }));

    new CfnOutput(this, 'DeployRoleArn', { value: role.roleArn });

    // Account bootstrap (issue #395): a separate GitHub environment and role, so the deploy workflows cannot use it.
    const bootstrapRole = new Role(this, 'AccountBootstrapRole', {
      roleName: ACCOUNT_BOOTSTRAP.roleName,
      description: 'Assumed by the account-bootstrap workflow; can only assume the management-account bootstrapper role.',
      maxSessionDuration: Duration.hours(1),
      assumedBy: new WebIdentityPrincipal(provider.oidcProviderArn, {
        StringEquals: {
          'token.actions.githubusercontent.com:aud': 'sts.amazonaws.com',
          'token.actions.githubusercontent.com:sub': `repo:${owner}/${repository}:environment:${ACCOUNT_BOOTSTRAP.githubEnvironment}`,
        },
      }),
    });
    bootstrapRole.addToPolicy(new PolicyStatement({
      actions: ['sts:AssumeRole'],
      resources: [`arn:aws:iam::*:role/${ACCOUNT_BOOTSTRAP.managementRoleName}`],
    }));
    new CfnOutput(this, 'AccountBootstrapRoleArn', { value: bootstrapRole.roleArn });
    NagSuppressions.addResourceSuppressions(bootstrapRole, [
      {
        id: 'AwsSolutions-IAM5',
        reason: `The management account ID is not stored in this public repository; the role may assume only ${ACCOUNT_BOOTSTRAP.managementRoleName}, whose trust policy names this role.`,
        appliesTo: [`Resource::arn:aws:iam::*:role/${ACCOUNT_BOOTSTRAP.managementRoleName}`],
      },
    ], true);

    NagSuppressions.addResourceSuppressions(role, [
      {
        id: 'AwsSolutions-IAM5',
        reason: 'Object-level access inside the Launchpad bucket and read access to the Forge stacks only.',
        appliesTo: [
          'Action::s3:GetBucket*',
          'Action::s3:GetObject*',
          'Action::s3:List*',
          'Action::s3:DeleteObject*',
          'Action::s3:Abort*',
          { regex: '/^Resource::<LaunchpadBucket.*\\.Arn>\\/\\*$/g' },
          { regex: '/^Resource::.*LaunchpadBucket.*\\/\\*$/g' },
          `Resource::arn:aws:cloudformation:${PLATFORM.region}:${PLATFORM.account}:stack/PervaxisForge-*/*`,
        ],
      },
    ], true);
  }
}
