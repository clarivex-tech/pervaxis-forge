/**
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
import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, delay, of } from 'rxjs';

import { environment } from '@env/environment';

/** The organization, branches and visibility every print repository uses (docs/FORGE_GITHUB_STUDIO_SPEC.md). */
export interface GitHubSettings {
	organization: string;
	mainBranch: string;
	defaultBranch: string;
	visibility: string;
}

/** Whether a repository name is valid and free in the Forge organization. */
export interface RepositoryAvailability {
	name: string;
	valid: boolean;
	available: boolean;
	reason: string | null;
	url: string;
}

/** Same rules as the Forge API (PrintRepositoryService.NameProblem). Returns null when the name is valid. */
export function repositoryNameProblem(name: string): string | null {
	if (!name.trim()) return 'Enter a repository name.';
	if (name.length > 100) return 'Use at most 100 characters.';
	if (!/^[A-Za-z0-9._-]+$/.test(name)) return 'Use only letters, digits, hyphens (-), underscores (_) and dots (.).';
	if (name === '.' || name === '..' || name.toLowerCase().endsWith('.git')) return 'This name is reserved by GitHub.';
	return null;
}

/** The suggested repository part per build type: -bff, -ui or -token-enrichment (spec G6). */
export function repositoryPartFor(type: string): string {
	if (['AngularShell', 'AngularMfe', 'AngularMfeRemote', 'Monolithic', 'Ionic'].includes(type)) return 'ui';
	if (type === 'IdentityTokenEnrichment') return 'token-enrichment';
	return 'bff';
}

export const DEFAULT_GITHUB_SETTINGS: GitHubSettings = {
	organization: 'clarivex-studio',
	mainBranch: 'main',
	defaultBranch: 'develop',
	visibility: 'private',
};

@Injectable({ providedIn: 'root' })
export class GitHubApiService {
	private readonly http = inject(HttpClient);
	private readonly baseUrl = `${environment.apiBaseUrl}/github`;

	getSettings(): Observable<GitHubSettings> {
		if (environment.useMockApi) return of(DEFAULT_GITHUB_SETTINGS);
		return this.http.get<GitHubSettings>(this.baseUrl);
	}

	checkAvailability(name: string): Observable<RepositoryAvailability> {
		if (environment.useMockApi) {
			const reason = repositoryNameProblem(name);
			return of({
				name,
				valid: reason === null,
				available: reason === null && name !== 'taken',
				reason: reason ?? (name === 'taken' ? `${DEFAULT_GITHUB_SETTINGS.organization}/${name} already exists.` : null),
				url: `https://github.com/${DEFAULT_GITHUB_SETTINGS.organization}/${name}`,
			}).pipe(delay(250));
		}
		return this.http.get<RepositoryAvailability>(`${this.baseUrl}/repositories/${encodeURIComponent(name)}/availability`);
	}
}
