// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '@core/auth/auth.config';
import { GenerateModuleRequest } from '../models/module-field.model';

@Injectable({
  providedIn: 'root'
})
export class ModuleGeneratorService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${inject(API_BASE_URL)}/module-generator`;

  async generateModule(request: GenerateModuleRequest): Promise<Blob> {
    try {
      const response = await firstValueFrom(
        this.http.post(`${this.apiUrl}/generate`, request, {
          responseType: 'blob'
        })
      );
      return response;
    } catch (error: any) {
      throw new Error(
        error?.error?.error || error?.message || 'Failed to generate module'
      );
    }
  }
}
