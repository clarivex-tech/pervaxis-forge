# Copyright (C) 2026 Clarivex Technologies Private Limited. All Rights Reserved.
import os
import re
import uuid

GUID = re.compile(r"[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}")
SOURCES = {"TokenGeneration_Authentication", "TokenGeneration_HostedAuth",
           "TokenGeneration_NewPasswordChallenge", "TokenGeneration_AuthenticateDevice",
           "TokenGeneration_RefreshTokens"}

def response_object(parent, key):
    value = parent.get(key)
    if value is None:
        value = {}
        parent[key] = value
    if not isinstance(value, dict):
        raise ValueError("Unsupported token response structure")
    return value

def handler(event, context):
    # Never log the event: it contains personal attributes and session data.
    # USER_POOL_ID is optional: Press Infra limits who can invoke the function to its own pool instead, because the
    # pool's trigger and the function's environment cannot reference each other in one stack.
    expected_pool = os.environ.get("USER_POOL_ID")
    if (event.get("version") != "2" or
        event.get("triggerSource") not in SOURCES or
        (expected_pool and event.get("userPoolId") != expected_pool) or
        event.get("region") != os.environ["POOL_REGION"]):
        raise ValueError("Unsupported token enrichment event")
    request = event.get("request")
    if not isinstance(request, dict):
        raise ValueError("Tenant assignment is required")
    attributes = request.get("userAttributes")
    value = attributes.get("custom:tenant_id") if isinstance(attributes, dict) else None
    if not isinstance(value, str) or not GUID.fullmatch(value):
        raise ValueError("Valid tenant assignment is required")
    tenant = uuid.UUID(value)
    if tenant.int == 0:
        raise ValueError("Valid tenant assignment is required")
    # Ignore clientMetadata. Only the protected Cognito attribute is authoritative.
    # Cognito can include explicit nulls; setdefault only handles absent keys.
    response = response_object(event, "response")
    overrides = response_object(response, "claimsAndScopeOverrideDetails")
    access = response_object(overrides, "accessTokenGeneration")
    response_object(access, "claimsToAddOrOverride")["tenant_id"] = str(tenant)
    # Preserve other overrides but never allow tenant_id to be suppressed.
    if access.get("claimsToSuppress") is None:
        access.pop("claimsToSuppress", None)
    else:
        access["claimsToSuppress"] = [key for key in access["claimsToSuppress"] if key != "tenant_id"]
    return event
