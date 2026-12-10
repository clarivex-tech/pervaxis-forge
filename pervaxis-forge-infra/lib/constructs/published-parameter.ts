import { ParameterTier, StringParameter } from 'aws-cdk-lib/aws-ssm';
import { Construct } from 'constructs';

export interface PublishedParameterProps {
  /** Full path from `parameterPath(...)`, for example `/pervaxis/loanlytic/dev/chat/usage-table`. */
  readonly path: string;
  /** An ID, name, endpoint or ARN. Never a secret value (spec R7.2): publish the secret's ARN instead. */
  readonly value: string;
  readonly description: string;
}

/**
 * A value Forge reads when it generates a print (spec R7, R10). Paths are a versioned contract (R7.3): renaming or
 * removing one is a breaking change.
 */
export class PublishedParameter extends Construct {
  readonly parameter: StringParameter;

  constructor(scope: Construct, id: string, props: PublishedParameterProps) {
    super(scope, id);
    if (!props.path.startsWith('/pervaxis/')) {
      throw new Error(`Published parameter paths must start with /pervaxis/ (got "${props.path}").`);
    }

    this.parameter = new StringParameter(this, 'Parameter', {
      parameterName: props.path,
      stringValue: props.value,
      description: props.description,
      tier: ParameterTier.STANDARD,
    });
  }
}
