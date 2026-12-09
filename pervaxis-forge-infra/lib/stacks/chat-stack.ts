import { CfnOutput, RemovalPolicy, Stack, type StackProps } from 'aws-cdk-lib';
import { AttributeType, BillingMode, Table, TableEncryption } from 'aws-cdk-lib/aws-dynamodb';
import type { Construct } from 'constructs';
import type { OnboardingInputs } from '../config/inputs';
import { parameterPath, resourceName } from '../config/naming';
import { ENVIRONMENT_SETTINGS } from '../config/settings';
import { classifyData } from '../config/tags';
import { PublishedParameter } from '../constructs/published-parameter';

/**
 * Key names the Genesis usage ledger (`Pervaxis.Genesis.Usage.AWS`) requires. They are case-sensitive; a table with
 * other key names fails with "The provided key element does not match the schema".
 */
export const USAGE_TABLE_KEYS = { partitionKey: 'tenantId', sortKey: 'meterMonth' } as const;

export interface ChatStackProps extends StackProps {
  readonly inputs: OnboardingInputs;
}

/**
 * Chat resources (spec R4.4). First slice: the chat usage table only. The Knowledge Base comes later.
 */
export class ChatStack extends Stack {
  readonly usageTable: Table;
  readonly usageTableParameter: PublishedParameter;

  constructor(scope: Construct, id: string, props: ChatStackProps) {
    const settings = ENVIRONMENT_SETTINGS[props.inputs.environment];
    super(scope, id, {
      ...props,
      description: `Press Infra chat resources for ${props.inputs.domain} (${props.inputs.environment}).`,
      terminationProtection: settings.stackTerminationProtection,
    });

    this.usageTable = new Table(this, 'UsageTable', {
      tableName: resourceName(props.inputs, 'usage'),
      partitionKey: { name: USAGE_TABLE_KEYS.partitionKey, type: AttributeType.STRING },
      sortKey: { name: USAGE_TABLE_KEYS.sortKey, type: AttributeType.STRING },
      billingMode: BillingMode.PAY_PER_REQUEST,
      // AWS-managed KMS key: encrypted at rest, and key use is visible in CloudTrail (R5.3).
      encryption: TableEncryption.AWS_MANAGED,
      // On in every environment: the table is small, so the cost is negligible, and usage history is billing data.
      pointInTimeRecoverySpecification: { pointInTimeRecoveryEnabled: true },
      deletionProtection: settings.tableDeletionProtection,
      // Data resources are never deleted with the stack (R5.1).
      removalPolicy: RemovalPolicy.RETAIN,
    });
    classifyData(this.usageTable, 'confidential');

    this.usageTableParameter = new PublishedParameter(this, 'UsageTableName', {
      path: parameterPath(props.inputs, 'chat', 'usage-table'),
      value: this.usageTable.tableName,
      description: `Chat usage ledger table (partition key ${USAGE_TABLE_KEYS.partitionKey}, sort key ${USAGE_TABLE_KEYS.sortKey}).`,
    });

    new CfnOutput(this, 'UsageTableNameOutput', { value: this.usageTable.tableName });
    new CfnOutput(this, 'UsageTableParameterOutput', { value: this.usageTableParameter.parameter.parameterName });
  }
}
