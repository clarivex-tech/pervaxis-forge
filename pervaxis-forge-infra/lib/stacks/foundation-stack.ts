// Copyright © Clarivex Technologies. All rights reserved.

import { Stack, type StackProps } from 'aws-cdk-lib';
import { CfnBudget } from 'aws-cdk-lib/aws-budgets';
import type { Construct } from 'constructs';
import { parseFoundationOptions, type OnboardingInputs } from '../config/inputs';
import { CONTRACT_VERSION, parameterPath, resourceName } from '../config/naming';
import { ENVIRONMENT_SETTINGS } from '../config/settings';
import { PublishedParameter } from '../constructs/published-parameter';

export interface FoundationStackProps extends StackProps {
  readonly inputs: OnboardingInputs;
  readonly monthlyBudget: string;
}

export class FoundationStack extends Stack {
  constructor(scope: Construct, id: string, props: FoundationStackProps) {
    super(scope, id, {
      ...props,
      description: `Press Infra foundation for ${props.inputs.domain} (${props.inputs.environment}).`,
      terminationProtection: ENVIRONMENT_SETTINGS[props.inputs.environment].stackTerminationProtection,
    });

    const options = parseFoundationOptions((key) => key === 'foundation' ? 'true' : props.monthlyBudget);
    if (!options) {
      throw new Error('Foundation options are required.');
    }
    new CfnBudget(this, 'Budget', {
      budget: {
        budgetName: resourceName(props.inputs, 'budget'),
        budgetType: 'COST',
        timeUnit: 'MONTHLY',
        budgetLimit: { amount: Number(options.monthlyBudget), unit: 'USD' },
      },
      notificationsWithSubscribers: [80, 100].map((threshold) => ({
        notification: {
          notificationType: 'ACTUAL',
          comparisonOperator: 'GREATER_THAN',
          threshold,
          thresholdType: 'PERCENTAGE',
        },
        subscribers: [{ subscriptionType: 'EMAIL', address: props.inputs.owner }],
      })),
    });

    new PublishedParameter(this, 'ContractVersion', {
      path: parameterPath(props.inputs, 'contract-version'),
      value: CONTRACT_VERSION,
      description: 'Press Infra SSM contract version.',
    });
    new PublishedParameter(this, 'Region', {
      path: parameterPath(props.inputs, 'region'),
      value: props.inputs.region,
      description: 'Region of the domain environment.',
    });
  }
}
