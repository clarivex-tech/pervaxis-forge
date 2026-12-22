import assert from 'node:assert/strict';
import { test } from 'node:test';
import { standardTags, TAG_KEYS } from '../lib/config/tags';
import type { StackArea } from '../lib/config/naming';
import { build, ENVIRONMENTS } from './support';

/**
 * Every resource type used by Press Infra must be listed here (spec R3.7, R3.9). A new type fails the test until it
 * is added, so nobody adds an untagged resource by accident.
 * - `list`: CloudFormation `Tags: [{ Key, Value }]`
 * - `map`:  CloudFormation `Tags: { key: value }`
 * - `userPool`: Cognito `UserPoolTags: { key: value }`
 * - `budget`: AWS Budgets `ResourceTags: [{ Key, Value }]`
 */
type TagFormat = 'list' | 'map' | 'userPool' | 'budget';
const TAGGABLE: Readonly<Record<string, TagFormat>> = {
  'AWS::DynamoDB::Table': 'list',
  'AWS::SSM::Parameter': 'map',
  'AWS::Logs::LogGroup': 'list',
  'AWS::IAM::Role': 'list',
  'AWS::Lambda::Function': 'list',
  'AWS::SecretsManager::Secret': 'list',
  'AWS::Cognito::UserPool': 'userPool',
  'AWS::S3::Bucket': 'list',
  'AWS::CloudFront::Distribution': 'list',
  'AWS::Budgets::Budget': 'budget',
  'AWS::EC2::SecurityGroup': 'list',
  'AWS::RDS::DBInstance': 'list',
  'AWS::RDS::DBSubnetGroup': 'list',
  'AWS::RDS::DBParameterGroup': 'list',
  'AWS::SNS::Topic': 'list',
  'AWS::CloudWatch::Alarm': 'list',
};

/**
 * Types AWS does not allow to be tagged (spec R3.9). Keep this in sync with the README. The Cognito domain, app client
 * and groups take no tags; the pool that holds them does. Policies, permissions and custom resources are not tagged
 * resources.
 */
const NOT_TAGGABLE: ReadonlySet<string> = new Set([
  'AWS::CDK::Metadata',
  'AWS::IAM::Policy',
  'AWS::Lambda::Permission',
  'AWS::Cognito::UserPoolDomain',
  'AWS::Cognito::UserPoolClient',
  'AWS::Cognito::UserPoolGroup',
  'Custom::PlatformAdmin',
  'AWS::S3::BucketPolicy',
  'AWS::CloudFront::OriginAccessControl',
  'AWS::Lambda::Url',
  'AWS::EC2::SecurityGroupIngress',
  'AWS::SNS::Subscription',
  'AWS::SNS::TopicPolicy',
  'AWS::Logs::QueryDefinition',
]);

/** Data resources also carry a data classification (R3.5). The user pool holds users and their tenant assignments. */
const DATA_RESOURCES: ReadonlySet<string> = new Set(['AWS::DynamoDB::Table', 'AWS::Cognito::UserPool', 'AWS::RDS::DBInstance']);

interface Resource {
  readonly Type: string;
  readonly Properties?: { readonly Tags?: unknown; readonly UserPoolTags?: unknown; readonly ResourceTags?: unknown };
}

function tagsOf(resource: Resource, format: TagFormat): Record<string, string> {
  if (format === 'userPool') {
    return (resource.Properties?.UserPoolTags ?? {}) as Record<string, string>;
  }
  const raw = format === 'budget' ? resource.Properties?.ResourceTags : resource.Properties?.Tags;
  if (format === 'map') {
    return (raw ?? {}) as Record<string, string>;
  }
  const list = (raw ?? []) as ReadonlyArray<{ Key: string; Value: string }>;
  return Object.fromEntries(list.map((tag) => [tag.Key, tag.Value]));
}

for (const environment of ENVIRONMENTS) {
  for (const options of [undefined, { monthlyBudget: '50' }]) {
    test(`${environment}${options ? ' with Foundation' : ''}: every resource carries the standard tags with the input values`, () => {
      const { inputs, templates } = build(environment, options, environment === 'dev' && !!options, !!options);
      let checked = 0;

      for (const { name, template } of templates) {
        const area = name.split('-').at(-1)!.toLowerCase() as StackArea;
        const expected = standardTags(inputs, area);
        const resources = template.toJSON()['Resources'] as Record<string, Resource>;

        for (const [id, resource] of Object.entries(resources)) {
          if (NOT_TAGGABLE.has(resource.Type)) {
            continue;
          }
          const format = TAGGABLE[resource.Type];
          assert.ok(format, `${name}/${id}: resource type ${resource.Type} is not listed as taggable or not taggable.`);

          const tags = tagsOf(resource, format);
          for (const [key, value] of Object.entries(expected)) {
            assert.equal(tags[key], value, `${name}/${id} (${resource.Type}): tag ${key}`);
          }
          if (DATA_RESOURCES.has(resource.Type)) {
            assert.equal(tags[TAG_KEYS.dataClassification], 'confidential', `${name}/${id}: data classification`);
          }
          checked++;
        }
      }

      assert.ok(checked > 0, 'No resources were checked.');
    });
  }
}
