import * as path from 'node:path';
import { CfnOutput, Duration, RemovalPolicy, Stack, type StackProps } from 'aws-cdk-lib';
import type { ICertificate } from 'aws-cdk-lib/aws-certificatemanager';
import {
  AllowedMethods,
  Distribution,
  HeadersFrameOption,
  HeadersReferrerPolicy,
  HttpVersion,
  PriceClass,
  ResponseHeadersPolicy,
  SecurityPolicyProtocol,
  ViewerProtocolPolicy,
} from 'aws-cdk-lib/aws-cloudfront';
import { S3BucketOrigin } from 'aws-cdk-lib/aws-cloudfront-origins';
import { AaaaRecord, ARecord, type IHostedZone, RecordTarget } from 'aws-cdk-lib/aws-route53';
import { CloudFrontTarget } from 'aws-cdk-lib/aws-route53-targets';
import { BlockPublicAccess, Bucket, BucketEncryption, ObjectOwnership } from 'aws-cdk-lib/aws-s3';
import { BucketDeployment, Source } from 'aws-cdk-lib/aws-s3-deployment';
import { NagSuppressions } from 'cdk-nag';
import type { Construct } from 'constructs';
import { DOMAIN, PLATFORM } from '../config';

/** The landing page files, next to lib/. Runs from dist/lib/stacks. */
export const SITE_DIR = path.join(__dirname, '..', '..', '..', 'site');

/**
 * The landing page CSP: the page is one HTML file and one stylesheet from the same origin, with no scripts, forms,
 * frames or third-party content.
 */
export const SITE_CONTENT_SECURITY_POLICY =
  "default-src 'none'; style-src 'self'; img-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";

export interface SiteStackProps extends StackProps {
  readonly zone: IHostedZone;
  readonly certificate: ICertificate;
}

/**
 * The public landing page at pervaxis.io and www.pervaxis.io (#445): what Pervaxis is, and a link to sign in to Forge.
 * Static files in a private bucket behind CloudFront, uploaded by this stack.
 */
export class SiteStack extends Stack {
  readonly bucket: Bucket;
  readonly distribution: Distribution;

  constructor(scope: Construct, id: string, props: SiteStackProps) {
    super(scope, id, props);

    this.bucket = new Bucket(this, 'SiteBucket', {
      bucketName: `${PLATFORM.prefix}-site-${PLATFORM.account}`,
      blockPublicAccess: BlockPublicAccess.BLOCK_ALL,
      encryption: BucketEncryption.S3_MANAGED,
      enforceSSL: true,
      objectOwnership: ObjectOwnership.BUCKET_OWNER_ENFORCED,
      // Only the page files, which this stack uploads again. Retained so a stack deletion never fails on a full bucket.
      removalPolicy: RemovalPolicy.RETAIN,
    });

    const headers = new ResponseHeadersPolicy(this, 'SiteHeaders', {
      responseHeadersPolicyName: `${PLATFORM.prefix}-site-headers`,
      comment: 'Landing page: strict CSP and the standard security headers.',
      securityHeadersBehavior: {
        contentSecurityPolicy: { contentSecurityPolicy: SITE_CONTENT_SECURITY_POLICY, override: true },
        strictTransportSecurity: {
          accessControlMaxAge: Duration.days(365),
          includeSubdomains: true,
          override: true,
        },
        contentTypeOptions: { override: true },
        frameOptions: { frameOption: HeadersFrameOption.DENY, override: true },
        referrerPolicy: { referrerPolicy: HeadersReferrerPolicy.STRICT_ORIGIN_WHEN_CROSS_ORIGIN, override: true },
      },
    });

    this.distribution = new Distribution(this, 'SiteDistribution', {
      comment: `${PLATFORM.prefix}-site`,
      domainNames: [DOMAIN.apex, DOMAIN.www],
      certificate: props.certificate,
      minimumProtocolVersion: SecurityPolicyProtocol.TLS_V1_2_2021,
      defaultRootObject: 'index.html',
      priceClass: PriceClass.PRICE_CLASS_100,
      httpVersion: HttpVersion.HTTP2_AND_3,
      defaultBehavior: {
        origin: S3BucketOrigin.withOriginAccessControl(this.bucket),
        viewerProtocolPolicy: ViewerProtocolPolicy.REDIRECT_TO_HTTPS,
        allowedMethods: AllowedMethods.ALLOW_GET_HEAD,
        responseHeadersPolicy: headers,
        compress: true,
      },
      // One page: any unknown path shows it.
      errorResponses: [403, 404].map((httpStatus) => ({
        httpStatus,
        responseHttpStatus: 404,
        responsePagePath: '/index.html',
        ttl: Duration.minutes(5),
      })),
    });

    const target = RecordTarget.fromAlias(new CloudFrontTarget(this.distribution));
    for (const [idName, recordName] of [['Apex', DOMAIN.apex], ['Www', DOMAIN.www]] as const) {
      new ARecord(this, `${idName}A`, { zone: props.zone, recordName, target });
      new AaaaRecord(this, `${idName}Aaaa`, { zone: props.zone, recordName, target });
    }

    new BucketDeployment(this, 'SiteFiles', {
      sources: [Source.asset(SITE_DIR)],
      destinationBucket: this.bucket,
      distribution: this.distribution,
      distributionPaths: ['/*'],
      prune: true,
      memoryLimit: 256,
    });

    new CfnOutput(this, 'SiteUrl', { value: `https://${DOMAIN.apex}` });
    new CfnOutput(this, 'SiteDistributionId', { value: this.distribution.distributionId });

    NagSuppressions.addResourceSuppressions(this.bucket, [
      { id: 'AwsSolutions-S1', reason: 'Access logs are left off to keep cost at the minimum; the bucket holds only the public landing page.' },
    ]);
    NagSuppressions.addResourceSuppressions(this.distribution, [
      { id: 'AwsSolutions-CFR1', reason: 'No geo restriction: the page is public and used from anywhere.' },
      { id: 'AwsSolutions-CFR2', reason: 'AWS WAF costs at least ~$6/month; the page is static with no forms or scripts.' },
      { id: 'AwsSolutions-CFR3', reason: 'Access logs are left off to keep cost at the minimum.' },
    ]);
    // The CDK upload helper (a Lambda in this stack, run only during deployment).
    const uploadHelper = this.node.children.find((child) => child.node.id.startsWith('Custom::CDKBucketDeployment'));
    if (!uploadHelper) {
      throw new Error('The CDK upload helper was not found.');
    }
    NagSuppressions.addResourceSuppressions(uploadHelper, [
      { id: 'AwsSolutions-IAM4', reason: 'CDK upload helper: the AWS managed basic execution policy only lets it write its own logs.' },
      { id: 'AwsSolutions-IAM5', reason: 'CDK upload helper: copies objects from the CDK asset bucket into the site bucket (object-level wildcards) and invalidates this distribution.' },
      { id: 'AwsSolutions-L1', reason: 'CDK upload helper: its runtime is chosen by the CDK library and updated with it.' },
    ], true);
  }
}
