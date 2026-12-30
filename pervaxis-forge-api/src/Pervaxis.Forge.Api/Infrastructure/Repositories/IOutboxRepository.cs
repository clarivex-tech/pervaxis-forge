/*
 ************************************************************************
 * Copyright (C) 2026 Clarivex Technologies Private Limited
 * All Rights Reserved.
 *
 * NOTICE: All intellectual and technical concepts contained
 * herein are proprietary to Clarivex Technologies Private Limited
 * and may be covered by Indian and Foreign Patents,
 * patents in process, and are protected by trade secret or
 * copyright law. Dissemination of this information or reproduction
 * of this material is strictly forbidden unless prior written
 * permission is obtained from Clarivex Technologies Private Limited.
 *
 * Product:   Pervaxis Platform
 * Website:   https://clarivex.tech
 ************************************************************************
 */

using Pervaxis.Forge.Api.Data.Entities.Identity;
using System.Text.Json;

namespace Pervaxis.Forge.Api.Infrastructure.Repositories;

public interface IOutboxRepository
{
	Task<Outbox> AppendEventAsync(
		Guid tenantId,
		string eventType,
		Guid aggregateId,
		JsonDocument payload,
		string idempotencyKey,
		CancellationToken cancellationToken = default);

	Task<IEnumerable<Outbox>> GetUnpublishedEventsAsync(
		Guid tenantId,
		int limit = 100,
		CancellationToken cancellationToken = default);

	Task<IEnumerable<Outbox>> GetAllUnpublishedEventsAsync(
		int limit = 1000,
		CancellationToken cancellationToken = default);

	Task MarkAsPublishedAsync(
		Guid tenantId,
		Guid eventId,
		CancellationToken cancellationToken = default);

	Task RecordPublishAttemptAsync(
		Guid tenantId,
		Guid eventId,
		CancellationToken cancellationToken = default);

	Task<int> GetEventCountAsync(
		Guid tenantId,
		bool publishedOnly = false,
		CancellationToken cancellationToken = default);
}
