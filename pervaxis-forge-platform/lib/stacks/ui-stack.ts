import { CfnOutput, Duration, RemovalPolicy, Stack, type StackProps } from 'aws-cdk-lib';
import {
  AllowedMethods,
  Distribution,
  HttpVersion,
  PriceClass,
  ResponseHeadersPolicy,
  ViewerProtocolPolicy,
} from 'aws-cdk-lib/aws-cloudfront';
import { S3BucketOrigin } from 'aws-cdk-lib/aws-cloudfront-origins';
import { BlockPublicAccess, Bucket, BucketEncryption, ObjectOwnership } from 'aws-cdk-lib/aws-s3';
import { NagSuppressions } from 'cdk-nag';
import type { Construct } from 'constructs';
import { PLATFORM } from '../config';

/** Launchpad UI: a private bucket served only through CloudFront. The deploy workflow uploads the built app. */
export class UiStack extends Stack {
  readonly bucket: Bucket;
  readonly distribution: Distribution;

  constructor(scope: Construct, id: string, props: StackProps) {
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

    this.distribution = new Distribution(this, 'LaunchpadDistribution', {
      comment: `${PLATFORM.prefix}-launchpad`,
      // Off during the API key incident (#439): the Launchpad has no sign-in yet. Turn it back on only when it signs
      // users in with Cognito and calls the API with their token.
      enabled: false,
      defaultRootObject: 'index.html',
      priceClass: PriceClass.PRICE_CLASS_100,
      httpVersion: HttpVersion.HTTP2_AND_3,
      defaultBehavior: {
        origin: S3BucketOrigin.withOriginAccessControl(this.bucket),
        viewerProtocolPolicy: ViewerProtocolPolicy.REDIRECT_TO_HTTPS,
        allowedMethods: AllowedMethods.ALLOW_GET_HEAD,
        responseHeadersPolicy: ResponseHeadersPolicy.SECURITY_HEADERS,
      },
      // Angular routes are client-side: unknown paths serve the app.
      errorResponses: [403, 404].map((httpStatus) => ({
        httpStatus,
        responseHttpStatus: 200,
        responsePagePath: '/index.html',
        ttl: Duration.minutes(5),
      })),
    });

    new CfnOutput(this, 'LaunchpadUrl', { value: `https://${this.distribution.distributionDomainName}` });
    new CfnOutput(this, 'LaunchpadBucketName', { value: this.bucket.bucketName });
    new CfnOutput(this, 'LaunchpadDistributionId', { value: this.distribution.distributionId });

    NagSuppressions.addResourceSuppressions(this.bucket, [
      { id: 'AwsSolutions-S1', reason: 'Access logs are left off to keep cost at the minimum; the bucket only holds the public UI build.' },
    ]);
    NagSuppressions.addResourceSuppressions(this.distribution, [
      { id: 'AwsSolutions-CFR1', reason: 'No geo restriction: the UI is used from anywhere.' },
      { id: 'AwsSolutions-CFR2', reason: 'AWS WAF costs at least ~$6/month; left off to keep cost at the minimum.' },
      { id: 'AwsSolutions-CFR3', reason: 'Access logs are left off to keep cost at the minimum.' },
      { id: 'AwsSolutions-CFR4', reason: 'The default CloudFront domain is used, so the TLS policy cannot be set without a custom certificate.' },
    ]);
  }
}
