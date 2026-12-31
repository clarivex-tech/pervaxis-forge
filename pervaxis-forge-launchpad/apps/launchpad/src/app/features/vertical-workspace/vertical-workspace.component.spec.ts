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
import { TestBed } from '@angular/core/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { FRAPPE_API_SERVICE, MockFrappeApiService } from '@core/api/frappe-api.service';
import { GENERATION_API_SERVICE } from '@core/api/generation-api.service';
import { STARTER_APPS_API_SERVICE } from '@core/api/starter-apps-api.service';
import { VERTICAL_API_SERVICE } from '@core/api/vertical-api.service';
import { VerticalWorkspaceComponent } from './vertical-workspace.component';

describe('VerticalWorkspaceComponent', () => {
	it('shows Launch Starter Apps and Generate Services as two separate sections', () => {
		TestBed.configureTestingModule({
			imports: [VerticalWorkspaceComponent],
			providers: [
				provideNoopAnimations(),
				provideRouter([]),
				{ provide: ActivatedRoute, useValue: { snapshot: { paramMap: { get: () => 'demo1' } } } },
				{
					provide: VERTICAL_API_SERVICE,
					useValue: {
						getVertical: () => of({ slug: 'demo1', displayName: 'Demo', cloudProvider: 'AWS', environments: ['dev'] }),
					},
				},
				{ provide: FRAPPE_API_SERVICE, useClass: MockFrappeApiService },
				{
					provide: GENERATION_API_SERVICE,
					useValue: { getRecentGenerations: () => of([]), listGeneratedServices: () => of([]) },
				},
				{
					provide: STARTER_APPS_API_SERVICE,
					useValue: {
						getStatus: () => of({ verticalSlug: 'demo1', environment: 'dev', state: 'notStarted', steps: [], uiUrl: null, bffUrl: null }),
						runNext: jest.fn(),
					},
				},
			],
		});
		const fixture = TestBed.createComponent(VerticalWorkspaceComponent);
		fixture.detectChanges();
		fixture.detectChanges();
		const element = fixture.nativeElement as HTMLElement;

		const headings = Array.from(element.querySelectorAll('.paths h2')).map((h) => h.textContent?.trim());
		expect(headings).toEqual(['Launch Starter Apps', 'Generate Services']);
		const generate = element.querySelector('.generate-section .generate-btn') as HTMLElement;
		expect(generate.textContent).toContain('Generate Services');
		// One generate entry point: the header no longer has a competing button.
		expect(element.querySelectorAll('.generate-btn')).toHaveLength(1);
		const moduleGenerator = element.querySelector('.generate-section .module-generator-btn') as HTMLElement;
		expect(moduleGenerator.textContent).toContain('Module Generator');
	});
});
