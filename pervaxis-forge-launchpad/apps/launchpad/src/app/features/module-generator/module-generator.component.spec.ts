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
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideNoopAnimations } from '@angular/platform-browser/animations';
import { ActivatedRoute } from '@angular/router';
import { of } from 'rxjs';
import { VERTICAL_API_SERVICE } from '@core/api/vertical-api.service';
import { ModuleGeneratorComponent } from './module-generator.component';

function create(slug: string | null): ModuleGeneratorComponent {
	TestBed.configureTestingModule({
		imports: [ModuleGeneratorComponent],
		providers: [
			provideNoopAnimations(),
			provideHttpClient(),
			provideHttpClientTesting(),
			{ provide: ActivatedRoute, useValue: { snapshot: { paramMap: { get: () => slug } } } },
			{ provide: VERTICAL_API_SERVICE, useValue: { listVerticals: () => of([{ slug: 'alpha' }, { slug: 'beta' }]) } },
		],
	});
	const fixture = TestBed.createComponent(ModuleGeneratorComponent);
	fixture.detectChanges();
	return fixture.componentInstance;
}

describe('ModuleGeneratorComponent', () => {
	it('preselects the vertical from the route slug and lists it', () => {
		const component = create('test-vertical');
		expect(component.moduleForm.get('vertical')?.value).toBe('test-vertical');
		expect(component.verticals()).toContain('test-vertical');
	});

	it('enables Generate once the form is valid and a field is added', () => {
		const component = create('test-vertical');
		expect(component.canGenerate()).toBe(false);

		component.moduleForm.patchValue({ moduleName: 'Invoice' });
		expect(component.canGenerate()).toBe(false);

		component.fieldForm.patchValue({ name: 'amount', type: 'decimal' });
		component.addField();
		expect(component.canGenerate()).toBe(true);

		component.moduleForm.patchValue({ moduleName: '' });
		expect(component.canGenerate()).toBe(false);
	});

	it('sends non-null booleans for fields added after the form was reset', () => {
		const component = create('test-vertical');
		component.fieldForm.patchValue({ name: 'first', type: 'string' });
		component.addField();
		component.fieldForm.patchValue({ name: 'second', type: 'decimal' });
		component.addField();

		for (const field of component.moduleFields()) {
			expect(field.isRequired).toBe(false);
			expect(field.includeInList).toBe(true);
			expect(field.includeInForm).toBe(true);
			expect(field.isReadOnly).toBe(false);
		}
	});

	it('fills the vertical dropdown from the API and keeps the route slug', () => {
		const component = create('test-vertical');
		expect(component.verticals()).toEqual(['test-vertical', 'alpha', 'beta']);
	});

	it('leaves the vertical empty when the route has no slug', () => {
		const component = create(null);
		expect(component.moduleForm.get('vertical')?.value).toBe('');
	});
});
