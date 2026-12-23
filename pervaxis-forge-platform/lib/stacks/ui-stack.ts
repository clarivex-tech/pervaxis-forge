import { CfnOutput, Duration, RemovalPolicy, Stack, type StackProps } from 'aws-cdk-lib';
import {
  AllowedMethods,
  Distribution,
  FunctionCode,
  FunctionEventType,
  FunctionRuntime,
  Function as CloudFrontFunction,
  HttpVersion,
  PriceClass,
  ResponseHeadersPolicy,
  SecurityPolicyProtocol,
  ViewerProtocolPolicy,
} from 'aws-cdk-lib/aws-cloudfront';
import type { ICertificate } from 'aws-cdk-lib/aws-certificatemanager';
import { S3BucketOrigin } from 'aws-cdk-lib/aws-cloudfront-origins';
import { AaaaRecord, ARecord, type IHostedZone, RecordTarget } from 'aws-cdk-lib/aws-route53';
import { CloudFrontTarget } from 'aws-cdk-lib/aws-route53-targets';
import { BlockPublicAccess, Bucket, BucketEncryption, ObjectOwnership } from 'aws-cdk-lib/aws-s3';
import { NagSuppressions } from 'cdk-nag';
import type { Construct } from 'constructs';
import { DOMAIN, PLATFORM } from '../config';

/**
 * Viewer-request function (#447): requests for any other host (the distribution's cloudfront.net address) get a
 * permanent redirect to forge.pervaxis.io with the same path. The query string is dropped: sign-in callbacks only
 * return to forge.pervaxis.io, and the target host is fixed, so this cannot redirect anywhere else.
 */
export const LAUNCHPAD_HOST_REDIRECT = `function handler(event) {
  var request = event.request;
  var host = request.headers.host ? request.headers.host.value : '';
  if (host === '${DOMAIN.forge}') {
    return request;
  }
  return {
    statusCode: 301,
    statusDescription: 'Moved Permanently',
    headers: { location: { value: 'https://${DOMAIN.forge}' + request.uri } },
  };
}`;

export interface UiStackProps extends StackProps {
  readonly zone: IHostedZone;
  readonly certificate: ICertificate;
}

/** Launchpad UI: a private bucket served only through CloudFront. The deploy workflow uploads the built app. */
export class UiStack extends Stack {
  readonly bucket: Bucket;
  readonly distribution: Distribution;

  constructor(scope: Construct, id: string, props: UiStackProps) {
    super(scope, id, props);

    this.bucket = new Bucket(this, 'LaunchpadBucket', {
      bucketName: `${PLATFORM.prefix}-launchpad-${PLATFORM.account}`,
      blockPublicAccess: BlockPublicAccess.BLOCK_ALL,
      encryption: BucketEncryption.S3_MANAGED,
      enforceSSL: true,
      objectOwnership: ObjectOwnership.BUCKET_OWNER_ENFORCED,
      // The bucket only holds the built UI, which the workflow can upload again.
      removalPolicy: RemovalPolicy.RETAIN,
    });

    const hostRedirect = new CloudFrontFunction(this, 'LaunchpadHostRedirect', {
      functionName: `${PLATFORM.prefix}-launchpad-host-redirect`,
      comment: `Redirects the cloudfront.net address to ${DOMAIN.forge}.`,
      runtime: FunctionRuntime.JS_2_0,
      code: FunctionCode.fromInline(LAUNCHPAD_HOST_REDIRECT),
    });
    this.distribution = new Distribution(this, 'LaunchpadDistribution', {
      comment: `${PLATFORM.prefix}-launchpad`,
      // forge.pervaxis.io (#445) is the only address; the cloudfront.net address redirects to it (#447).
      domainNames: [DOMAIN.forge],
      certificate: props.certificate,
      minimumProtocolVersion: SecurityPolicyProtocol.TLS_V1_2_2021,
      // Back on after the API key incident (#439): the Launchpad signs users in with Cognito and holds no API key (#441).
      enabled: true,
      defaultRootObject: 'index.html',
      priceClass: PriceClass.PRICE_CLASS_100,
      httpVersion: HttpVersion.HTTP2_AND_3,
      defaultBehavior: {
        origin: S3BucketOrigin.withOriginAccessControl(this.bucket),
        viewerProtocolPolicy: ViewerProtocolPolicy.REDIRECT_TO_HTTPS,
        allowedMethods: AllowedMethods.ALLOW_GET_HEAD,
        responseHeadersPolicy: ResponseHeadersPolicy.SECURITY_HEADERS,
        functionAssociations: [{ function: hostRedirect, eventType: FunctionEventType.VIEWER_REQUEST }],
      },
      // Angular routes are client-side: unknown paths serve the app.
      errorResponses: [403, 404].map((httpStatus) => ({
        httpStatus,
        responseHttpStatus: 200,
        responsePagePath: '/index.html',
        ttl: Duration.minutes(5),
      })),
    });

    const target = RecordTarget.fromAlias(new CloudFrontTarget(this.distribution));
    new ARecord(this, 'ForgeA', { zone: props.zone, recordName: DOMAIN.forge, target });
    new AaaaRecord(this, 'ForgeAaaa', { zone: props.zone, recordName: DOMAIN.forge, target });

    new CfnOutput(this, 'LaunchpadUrl', { value: `https://${DOMAIN.forge}` });
    new CfnOutput(this, 'LaunchpadBucketName', { value: this.bucket.bucketName });
    new CfnOutput(this, 'LaunchpadDistributionId', { value: this.distribution.distributionId });

    NagSuppressions.addResourceSuppressions(this.bucket, [
      { id: 'AwsSolutions-S1', reason: 'Access logs are left off to keep cost at the minimum; the bucket only holds the public UI build.' },
    ]);
    NagSuppressions.addResourceSuppressions(this.distribution, [
      { id: 'AwsSolutions-CFR1', reason: 'No geo restriction: the UI is used from anywhere.' },
      { id: 'AwsSolutions-CFR2', reason: 'AWS WAF costs at least ~$6/month; left off to keep cost at the minimum.' },
      { id: 'AwsSolutions-CFR3', reason: 'Access logs are left off to keep cost at the minimum.' },

    ]);
  }
}
