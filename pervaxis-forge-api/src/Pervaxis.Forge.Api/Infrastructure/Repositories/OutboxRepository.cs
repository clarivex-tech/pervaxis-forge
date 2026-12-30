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

using Microsoft.EntityFrameworkCore;
using Pervaxis.Forge.Api.Data;
using Pervaxis.Forge.Api.Data.Entities.Identity;
using System.Text.Json;

namespace Pervaxis.Forge.Api.Infrastructure.Repositories;

public class OutboxRepository(ForgeDbContext context, ILogger<OutboxRepository> logger) : IOutboxRepository
{
	public async Task<Outbox> AppendEventAsync(
		Guid tenantId,
		string eventType,
		Guid aggregateId,
		JsonDocument payload,
		string idempotencyKey,
		CancellationToken cancellationToken = default)
	{
		logger.LogInformation("Appending outbox event: tenant {TenantId}, type {EventType}, aggregate {AggregateId}",
			tenantId, eventType, aggregateId);

		// Check for idempotency: prevent duplicate events with the same key
		var existing = await context.Outbox
			.FirstOrDefaultAsync(o => o.IdempotencyKey == idempotencyKey, cancellationToken);

		if (existing != null)
		{
			logger.LogDebug("Idempotency key already processed: {IdempotencyKey}", idempotencyKey);
			return existing;
		}

		var outboxEvent = new Outbox
		{
			EventId = Guid.NewGuid(),
			TenantId = tenantId,
			EventType = eventType,
			AggregateId = aggregateId,
			Payload = payload,
			IdempotencyKey = idempotencyKey,
			CreatedAt = DateTime.UtcNow
		};

		context.Outbox.Add(outboxEvent);
		await context.SaveChangesAsync(cancellationToken);

		logger.LogInformation("Outbox event appended: {EventId}", outboxEvent.EventId);
		return outboxEvent;
	}

	public async Task<IEnumerable<Outbox>> GetUnpublishedEventsAsync(
		Guid tenantId,
		int limit = 100,
		CancellationToken cancellationToken = default)
	{
		logger.LogDebug("Fetching unpublished events for tenant {TenantId}, limit {Limit}", tenantId, limit);

		return await context.Outbox
			.Where(o => o.TenantId == tenantId && o.PublishedAt == null)
			.OrderBy(o => o.CreatedAt)
			.Take(limit)
			.ToListAsync(cancellationToken);
	}

	public async Task<IEnumerable<Outbox>> GetAllUnpublishedEventsAsync(
		int limit = 1000,
		CancellationToken cancellationToken = default)
	{
		logger.LogDebug("Fetching all unpublished events globally, limit {Limit}", limit);

		return await context.Outbox
			.Where(o => o.PublishedAt == null)
			.OrderBy(o => o.CreatedAt)
			.Take(limit)
			.ToListAsync(cancellationToken);
	}

	public async Task MarkAsPublishedAsync(
		Guid tenantId,
		Guid eventId,
		CancellationToken cancellationToken = default)
	{
		logger.LogInformation("Marking event as published: tenant {TenantId}, event {EventId}", tenantId, eventId);

		var outboxEvent = await context.Outbox
			.FirstOrDefaultAsync(o => o.TenantId == tenantId && o.EventId == eventId, cancellationToken);

		if (outboxEvent == null)
		{
			logger.LogWarning("Outbox event not found: {EventId}", eventId);
			throw new KeyNotFoundException($"Outbox event with ID {eventId} not found.");
		}

		outboxEvent.PublishedAt = DateTime.UtcNow;
		outboxEvent.PublishAttempts++;
		outboxEvent.LastPublishAttemptAt = DateTime.UtcNow;

		context.Outbox.Update(outboxEvent);
		await context.SaveChangesAsync(cancellationToken);

		logger.LogInformation("Event marked as published: {EventId}", eventId);
	}

	public async Task RecordPublishAttemptAsync(
		Guid tenantId,
		Guid eventId,
		CancellationToken cancellationToken = default)
	{
		logger.LogInformation("Recording publish attempt: tenant {TenantId}, event {EventId}", tenantId, eventId);

		var outboxEvent = await context.Outbox
			.FirstOrDefaultAsync(o => o.TenantId == tenantId && o.EventId == eventId, cancellationToken);

		if (outboxEvent == null)
		{
			logger.LogWarning("Outbox event not found: {EventId}", eventId);
			throw new KeyNotFoundException($"Outbox event with ID {eventId} not found.");
		}

		outboxEvent.PublishAttempts++;
		outboxEvent.LastPublishAttemptAt = DateTime.UtcNow;

		context.Outbox.Update(outboxEvent);
		await context.SaveChangesAsync(cancellationToken);

		logger.LogInformation("Publish attempt recorded: {EventId}, attempt {Attempt}", eventId, outboxEvent.PublishAttempts);
	}

	public async Task<int> GetEventCountAsync(
		Guid tenantId,
		bool publishedOnly = false,
		CancellationToken cancellationToken = default)
	{
		var query = context.Outbox.Where(o => o.TenantId == tenantId);

		if (publishedOnly)
		{
			query = query.Where(o => o.PublishedAt != null);
		}

		return await query.CountAsync(cancellationToken);
	}
}
