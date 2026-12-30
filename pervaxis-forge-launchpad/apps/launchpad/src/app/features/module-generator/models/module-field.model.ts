// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

export interface ModuleField {
  name: string;
  type: 'string' | 'int' | 'decimal' | 'boolean' | 'date' | 'datetime' | 'enum';
  isRequired: boolean;
  maxLength?: number;
  minValue?: number;
  maxValue?: number;
  displayLabel?: string;
  description?: string;
  includeInList: boolean;
  includeInForm: boolean;
  enumValues?: string;
  isReadOnly: boolean;
}

export interface GenerateModuleRequest {
  moduleName: string;
  vertical: string;
  fields: ModuleField[];
  description?: string;
  pageSize: number;
  includeStatus: boolean;
  apiVersion: string;
}
