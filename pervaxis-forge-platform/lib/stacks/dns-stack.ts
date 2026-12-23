import { CfnOutput, Fn, RemovalPolicy, Stack, type StackProps } from 'aws-cdk-lib';
import { Certificate, CertificateValidation } from 'aws-cdk-lib/aws-certificatemanager';
import { CaaRecord, CaaTag, MxRecord, PublicHostedZone, TxtRecord } from 'aws-cdk-lib/aws-route53';
import type { Construct } from 'constructs';
import { DOMAIN } from '../config';

/**
 * The public DNS zone for pervaxis.io (#445). The domain is registered at Namecheap, which delegates to the name servers
 * this stack outputs. The landing page and forge.pervaxis.io records are added by the stacks that own those sites.
 */
export class DnsStack extends Stack {
  readonly zone: PublicHostedZone;
  /** pervaxis.io, www and forge, for both CloudFront distributions (CloudFront needs it in us-east-1). */
  readonly certificate: Certificate;

  constructor(scope: Construct, id: string, props: StackProps) {
    super(scope, id, props);

    this.zone = new PublicHostedZone(this, 'Zone', {
      zoneName: DOMAIN.apex,
      comment: 'Pervaxis public domain: landing page and the Forge wizard.',
    });
    // Deleting the zone would break the delegation at Namecheap and change the name servers.
    this.zone.applyRemovalPolicy(RemovalPolicy.RETAIN);

    // Only Amazon may issue certificates for the domain, and no one may issue wildcard certificates.
    new CaaRecord(this, 'Caa', {
      zone: this.zone,
      values: [
        { flag: 0, tag: CaaTag.ISSUE, value: 'amazon.com' },
        { flag: 0, tag: CaaTag.ISSUEWILD, value: ';' },
      ],
    });

    // The domain sends and receives no email: a null MX (RFC 7505), SPF that allows no sender, and DMARC that tells
    // receivers to reject anything claiming to be from it, so the domain cannot be used to spoof mail.
    new MxRecord(this, 'NoMail', { zone: this.zone, values: [{ priority: 0, hostName: '.' }] });
    new TxtRecord(this, 'NoMailSpf', { zone: this.zone, values: ['v=spf1 -all'] });
    new TxtRecord(this, 'NoMailDmarc', {
      zone: this.zone,
      recordName: '_dmarc',
      values: ['v=DMARC1; p=reject; sp=reject; adkim=s; aspf=s'],
    });

    // Validated through this zone, so it renews by itself. The deploy waits until Namecheap delegates to the zone.
    this.certificate = new Certificate(this, 'Certificate', {
      domainName: DOMAIN.apex,
      subjectAlternativeNames: [DOMAIN.www, DOMAIN.forge],
      validation: CertificateValidation.fromDns(this.zone),
    });

    new CfnOutput(this, 'NameServers', {
      description: `Set these as the custom name servers for ${DOMAIN.apex} at Namecheap.`,
      value: Fn.join(', ', this.zone.hostedZoneNameServers ?? []),
    });
    new CfnOutput(this, 'HostedZoneId', { value: this.zone.hostedZoneId });
  }
}
