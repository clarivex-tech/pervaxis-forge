// Copyright © Clarivex Technologies. All rights reserved.

import { CfnParameter, RemovalPolicy, Stack, type StackProps } from 'aws-cdk-lib';
import { CfnSecret } from 'aws-cdk-lib/aws-secretsmanager';
import { NagSuppressions } from 'cdk-nag';
import type { Construct } from 'constructs';
import type { OnboardingInputs } from '../config/inputs';
import { parameterPath, resourceName } from '../config/naming';
import { ENVIRONMENT_SETTINGS } from '../config/settings';
import { classifyData } from '../config/tags';
import { PublishedParameter } from '../constructs/published-parameter';

export interface IntegrationsStackProps extends StackProps {
  readonly inputs: OnboardingInputs;
}

export class IntegrationsStack extends Stack {
  constructor(scope: Construct, id: string, props: IntegrationsStackProps) {
    super(scope, id, {
      ...props,
      terminationProtection: ENVIRONMENT_SETTINGS[props.inputs.environment].stackTerminationProtection,
    });

    const secret = new CfnSecret(this, 'FrappeSecret', {
      name: resourceName(props.inputs, 'frappe'),
      description: 'Frappe credentials supplied by the operator.',
    });
    secret.applyRemovalPolicy(RemovalPolicy.RETAIN);
    classifyData(secret);
    NagSuppressions.addResourceSuppressions(secret, [{
      id: 'AwsSolutions-SMG4',
      reason: 'The external Frappe key is supplied and rotated manually by the operator.',
    }]);

    const baseUrl = new CfnParameter(this, 'FrappeBaseUrl', {
      type: 'String',
      default: 'https://example.invalid',
      description: 'Frappe base URL; replace the placeholder before use.',
    });
    new PublishedParameter(this, 'FrappeSecretArn', {
      path: parameterPath(props.inputs, 'integrations', 'frappe', 'secret-arn'),
      value: secret.ref,
      description: 'Frappe credential secret ARN.',
    });
    new PublishedParameter(this, 'FrappeBaseUrlParameter', {
      path: parameterPath(props.inputs, 'integrations', 'frappe', 'base-url'),
      value: baseUrl.valueAsString,
      description: 'Frappe base URL.',
    });
  }
}
