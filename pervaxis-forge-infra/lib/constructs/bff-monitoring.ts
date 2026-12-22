import { Duration } from 'aws-cdk-lib';
import { Alarm, ComparisonOperator, Metric, TreatMissingData } from 'aws-cdk-lib/aws-cloudwatch';
import { SnsAction } from 'aws-cdk-lib/aws-cloudwatch-actions';
import type { IFunction } from 'aws-cdk-lib/aws-lambda';
import { type ILogGroup, QueryDefinition, QueryString } from 'aws-cdk-lib/aws-logs';
import { Subscription, SubscriptionProtocol, Topic } from 'aws-cdk-lib/aws-sns';
import { NagSuppressions } from 'cdk-nag';
import { Construct } from 'constructs';
import { HOSTING } from '../config/settings';

export interface BffMonitoringProps {
  /** `<domain>-<environment>`, used in alarm, topic and query names. */
  readonly name: string;
  readonly bffFunction: IFunction;
  readonly bffLogs: ILogGroup;
  /** Receives the alarm emails (the owner input); the subscription must be confirmed once from the email. */
  readonly ownerEmail: string;
}

/**
 * Basic BFF monitoring (issue #422): alarms for failed invocations and 5xx responses, emailed to the owner, and saved
 * CloudWatch Logs Insights queries for the BFF's structured logs (correlation ID, user, failures, slow requests).
 */
export class BffMonitoring extends Construct {
  readonly topic: Topic;

  constructor(scope: Construct, id: string, props: BffMonitoringProps) {
    super(scope, id);
    const { name, bffFunction, bffLogs } = props;

    this.topic = new Topic(this, 'AlarmTopic', {
      topicName: `${name}-bff-alarms`,
      displayName: `Pervaxis ${name} BFF alarms`,
      enforceSSL: true,
    });
    // A fixed construct ID: topic.addSubscription(new EmailSubscription(...)) derives the ID from the email, which
    // then appears in logical IDs and in Press Infra's plan artifacts in this public repository.
    new Subscription(this, 'OwnerEmail', {
      topic: this.topic,
      protocol: SubscriptionProtocol.EMAIL,
      endpoint: props.ownerEmail,
    });
    NagSuppressions.addResourceSuppressions(this.topic, [
      {
        id: 'AwsSolutions-SNS2',
        reason:
          'The topic carries only alarm state changes, no application data. CloudWatch cannot publish to a topic ' +
          'encrypted with the AWS managed SNS key, and a customer managed key adds a monthly cost per vertical.',
      },
    ]);
    const action = new SnsAction(this.topic);

    // A failed invocation is what made the Function URL answer 502 without the app's headers (#412).
    const errors = new Alarm(this, 'ErrorsAlarm', {
      alarmName: `${name}-bff-errors`,
      alarmDescription: 'The BFF Lambda failed an invocation (the caller got a 502 from the Function URL). Check the BFF log group.',
      metric: bffFunction.metricErrors({ period: Duration.minutes(5), statistic: 'Sum' }),
      threshold: HOSTING.alarmErrorsPer5Minutes,
      evaluationPeriods: 1,
      comparisonOperator: ComparisonOperator.GREATER_THAN_OR_EQUAL_TO_THRESHOLD,
      treatMissingData: TreatMissingData.NOT_BREACHING,
    });
    // 5xx answered by the BFF itself and 502s from failed invocations.
    const serverErrors = new Alarm(this, 'Url5xxAlarm', {
      alarmName: `${name}-bff-5xx`,
      alarmDescription: 'The BFF returned server errors (5xx). Use the saved query "failed requests" to find them.',
      metric: new Metric({
        namespace: 'AWS/Lambda',
        metricName: 'Url5xxCount',
        dimensionsMap: { FunctionName: bffFunction.functionName },
        period: Duration.minutes(5),
        statistic: 'Sum',
      }),
      threshold: HOSTING.alarm5xxPer5Minutes,
      evaluationPeriods: 1,
      comparisonOperator: ComparisonOperator.GREATER_THAN_OR_EQUAL_TO_THRESHOLD,
      treatMissingData: TreatMissingData.NOT_BREACHING,
    });
    for (const alarm of [errors, serverErrors]) {
      alarm.addAlarmAction(action);
      alarm.addOkAction(action);
    }

    // The BFF writes compact JSON (Serilog): request audit entries carry CorrelationId, Actor, TenantId, Method, Path,
    // StatusCode and ElapsedMs. Placeholders in quotes are replaced before running the query.
    const request = ['@timestamp', 'Method', 'Path', 'StatusCode', 'ElapsedMs', 'Actor', 'TenantId', 'CorrelationId', '@m'];
    const queries: Array<[string, QueryString]> = [
      ['by-correlation-id', new QueryString({
        fields: ['@timestamp', '@l', '@m', 'StatusCode', 'Path'],
        filterStatements: ['CorrelationId = "paste-the-X-Correlation-ID-here"'],
        sort: '@timestamp asc',
      })],
      ['failed-requests', new QueryString({
        fields: request,
        filterStatements: ['AuditAction = "request" and StatusCode >= 500'],
        sort: '@timestamp desc',
        limit: 100,
      })],
      ['errors-and-exceptions', new QueryString({
        fields: ['@timestamp', '@l', '@m', '@x', '@message'],
        filterStatements: ['@l in ["Error", "Fatal"] or @message like /Exception|Task timed out|Runtime\\./'],
        sort: '@timestamp desc',
        limit: 100,
      })],
      ['slow-requests', new QueryString({
        fields: ['@timestamp', 'Method', 'Route', 'StatusCode', 'ElapsedMs', 'TenantId', 'CorrelationId'],
        filterStatements: ['@m like /Slow request/'],
        sort: 'ElapsedMs desc',
        limit: 100,
      })],
      ['by-user', new QueryString({
        fields: request,
        filterStatements: ['AuditAction = "request" and Actor = "paste-the-user-id-here"'],
        sort: '@timestamp desc',
        limit: 200,
      })],
    ];
    for (const [key, queryString] of queries) {
      new QueryDefinition(this, `Query-${key}`, {
        queryDefinitionName: `pervaxis/${name}/bff/${key}`,
        queryString,
        logGroups: [bffLogs],
      });
    }
  }
}
