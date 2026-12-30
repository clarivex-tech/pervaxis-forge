// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

import { Injectable, signal, computed } from '@angular/core';
import { GenerateModuleRequest } from '../models/module-field.model';

export interface ModuleGenerationState {
  request: GenerateModuleRequest | null;
  isGenerating: boolean;
  lastGeneratedModule: string | null;
  error: string | null;
}

@Injectable({
  providedIn: 'root'
})
export class ModuleGeneratorState {
  private readonly state = signal<ModuleGenerationState>({
    request: null,
    isGenerating: false,
    lastGeneratedModule: null,
    error: null
  });

  // Selectors (read-only signals)
  request = computed(() => this.state().request);
  isGenerating = computed(() => this.state().isGenerating);
  lastGeneratedModule = computed(() => this.state().lastGeneratedModule);
  error = computed(() => this.state().error);

  // Mutations
  setRequest(request: GenerateModuleRequest): void {
    this.state.update(s => ({ ...s, request }));
  }

  setIsGenerating(isGenerating: boolean): void {
    this.state.update(s => ({ ...s, isGenerating }));
  }

  setLastGeneratedModule(moduleName: string): void {
    this.state.update(s => ({ ...s, lastGeneratedModule: moduleName }));
  }

  setError(error: string | null): void {
    this.state.update(s => ({ ...s, error }));
  }

  reset(): void {
    this.state.set({
      request: null,
      isGenerating: false,
      lastGeneratedModule: null,
      error: null
    });
  }
}
