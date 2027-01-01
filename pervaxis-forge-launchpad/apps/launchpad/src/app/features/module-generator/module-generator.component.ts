// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

import { Component, DestroyRef, OnInit, inject, signal, computed } from '@angular/core';
import { FormBuilder, FormGroup, Validators, ReactiveFormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatDividerModule } from '@angular/material/divider';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatIconModule } from '@angular/material/icon';
import { MatCardModule } from '@angular/material/card';
import { MatTableModule } from '@angular/material/table';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { VERTICAL_API_SERVICE } from '@core/api/vertical-api.service';
import { ModuleGeneratorService } from './services/module-generator.service';
import { ModuleGeneratorState } from './state/module-generator.state';
import { ModuleField } from './models/module-field.model';

const FIELD_DEFAULTS = {
  type: 'string',
  isRequired: false,
  includeInList: true,
  includeInForm: true,
  isReadOnly: false
};

@Component({
  selector: 'forge-module-generator',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatDividerModule,
    MatProgressSpinnerModule,
    MatIconModule,
    MatCardModule,
    MatTableModule,
    MatCheckboxModule,
    MatSnackBarModule
  ],
  templateUrl: './module-generator.component.html',
  styleUrls: ['./module-generator.component.scss']
})
export class ModuleGeneratorComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly verticalApi = inject(VERTICAL_API_SERVICE);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(FormBuilder);
  private readonly service = inject(ModuleGeneratorService);
  private readonly state = inject(ModuleGeneratorState);
  private readonly snackBar = inject(MatSnackBar);

  // Form controls
  moduleForm!: FormGroup;
  fieldForm!: FormGroup;

  // State signals
  isLoading = signal(false);
  verticals = signal<string[]>([]);
  fieldTypes = signal(['string', 'int', 'decimal', 'boolean', 'date', 'datetime', 'enum']);

  // Fields table display
  displayedColumns = ['name', 'type', 'required', 'maxLength', 'actions'];

  // Module fields
  moduleFields = signal<ModuleField[]>([]);

  // Computed properties
  // Reactive Forms validity is not a signal, so mirror it; a computed over moduleForm.valid alone never updates.
  private readonly formValid = signal(false);
  canGenerate = computed(() => this.formValid() && this.moduleFields().length > 0);

  ngOnInit(): void {
    this.initializeFormControls();
    // The workspace link carries the vertical slug; keep it selectable even if the list has not loaded yet.
    const slug = this.route.snapshot.paramMap.get('slug');
    if (slug) {
      if (!this.verticals().includes(slug)) {
        this.verticals.update((list) => [...list, slug]);
      }
      this.moduleForm.patchValue({ vertical: slug });
    }
    this.formValid.set(this.moduleForm.valid);
    this.moduleForm.statusChanges.subscribe(() => this.formValid.set(this.moduleForm.valid));
    this.loadVerticals();
  }

  private loadVerticals(): void {
    this.verticalApi
      .listVerticals()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (list) =>
          this.verticals.update((current) => [...new Set([...current, ...list.map((vertical) => vertical.slug)])]),
        error: () => this.snackBar.open('Could not load verticals', 'Close', { duration: 3000 })
      });
  }

  private initializeFormControls(): void {
    this.moduleForm = this.fb.group({
      moduleName: ['', [Validators.required, Validators.minLength(3), Validators.maxLength(50)]],
      vertical: ['', Validators.required],
      description: ['', Validators.maxLength(500)],
      includeStatus: [true],
      pageSize: [20, [Validators.required, Validators.min(1), Validators.max(100)]],
      apiVersion: ['v1', Validators.required]
    });

    this.fieldForm = this.fb.group({
      name: ['', [Validators.required, Validators.minLength(1)]],
      type: ['string', Validators.required],
      isRequired: [false],
      maxLength: [null],
      minValue: [null],
      maxValue: [null],
      displayLabel: [''],
      description: [''],
      includeInList: [true],
      includeInForm: [true],
      enumValues: [''],
      isReadOnly: [false]
    });
  }

  addField(): void {
    if (!this.fieldForm.valid) {
      this.snackBar.open('Please fill required field information', 'Close', { duration: 3000 });
      return;
    }

    const raw = this.fieldForm.value;
    // The API binds these to non-nullable booleans; a null (e.g. after form.reset) is rejected with 400.
    const newField: ModuleField = {
      ...raw,
      isRequired: raw.isRequired ?? false,
      includeInList: raw.includeInList ?? true,
      includeInForm: raw.includeInForm ?? true,
      isReadOnly: raw.isReadOnly ?? false
    };
    const fields = this.moduleFields();
    
    if (fields.some(f => f.name.toLowerCase() === newField.name.toLowerCase())) {
      this.snackBar.open('Field name already exists', 'Close', { duration: 3000 });
      return;
    }

    this.moduleFields.set([...fields, newField]);
    this.fieldForm.reset(FIELD_DEFAULTS);
    this.snackBar.open('Field added successfully', 'Close', { duration: 2000 });
  }

  removeField(index: number): void {
    const fields = this.moduleFields();
    this.moduleFields.set(fields.filter((_, i) => i !== index));
  }

  async generateModule(): Promise<void> {
    if (!this.canGenerate()) {
      this.snackBar.open('Form is invalid or no fields defined', 'Close', { duration: 3000 });
      return;
    }

    this.isLoading.set(true);

    try {
      const request = {
        moduleName: this.moduleForm.value.moduleName,
        vertical: this.moduleForm.value.vertical,
        fields: this.moduleFields(),
        description: this.moduleForm.value.description,
        pageSize: this.moduleForm.value.pageSize,
        includeStatus: this.moduleForm.value.includeStatus,
        apiVersion: this.moduleForm.value.apiVersion
      };

      const zipBlob = await this.service.generateModule(request);
      this.downloadZip(zipBlob, request.moduleName);

      this.snackBar.open('Module generated successfully!', 'Close', { duration: 3000 });
      this.resetForms();
    } catch (error: any) {
      this.snackBar.open(`Generation failed: ${error.message}`, 'Close', { duration: 5000 });
    } finally {
      this.isLoading.set(false);
    }
  }

  private downloadZip(blob: Blob, moduleName: string): void {
    const url = window.URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = `module-${this.toKebabCase(moduleName)}.zip`;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    window.URL.revokeObjectURL(url);
  }

  private resetForms(): void {
    this.moduleForm.reset({
      includeStatus: true,
      pageSize: 20,
      apiVersion: 'v1'
    });
    this.moduleFields.set([]);
    this.fieldForm.reset(FIELD_DEFAULTS);
  }

  private toKebabCase(str: string): string {
    return str
      .replace(/([a-z0-9]|(?=[A-Z]))([A-Z])/g, '$1-$2')
      .toLowerCase();
  }
}
