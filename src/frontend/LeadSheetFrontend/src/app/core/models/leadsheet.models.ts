// LeadSheet Models and DTOs following backend architecture

import { LeadSheetStatus } from '../enums/leadsheet.enums';
// Import enums from the API client to ensure consistency
export { Genre, Category, DifficultyLevel, LicenseType } from '../../api/leadsheet-client';

export interface LeadSheetDto {
  id: string;
  title: string;
  composer: string;
  arranger?: string;
  genre: string;
  keySignature: string;
  tempo?: number;
  timeSignature?: string;
  difficulty: string;
  description?: string;
  price: number;
  durationSeconds?: number;
  status: LeadSheetStatus;
  hasConfirmedFiles: boolean;
  isPublished: boolean;
  publishedAt?: Date;
  createdBy: string;
  createdAt: Date;
  updatedAt: Date;
  version: number;
  
  // File references
  mainFileId?: string;
  mainFileObjectKey?: string;
  audioPreviewFileId?: string;
  audioPreviewUrl?: string;
  thumbnailFileId?: string;
  thumbnailUrl?: string;
  
  // Statistics
  downloadCount: number;
  ratingAverage: number;
  ratingCount: number;
  
  // Tags
  tags: string[];
}

export interface CreateDraftLeadSheetRequest {
  title: string;
  composer: string;
  arranger?: string;
  genre: string; // Will be mapped to Genre enum in service
  keySignature: string;
  tempo?: number;
  timeSignature?: string;
  difficulty: string; // Will be mapped to DifficultyLevel enum in service
  description?: string;
  price: number;
  tags?: string[];
}

export interface CreateDraftLeadSheetResponse {
  id: string;
  title: string;
  status: string;
  hasConfirmedFiles: boolean;
  createdAt: Date;
  message: string;
}

export interface UpdateLeadSheetRequest {
  title: string;
  composer: string;
  arranger?: string;
  genre: string;
  keySignature: string;
  tempo?: number;
  timeSignature?: string;
  difficulty: string;
  description?: string;
  price: number;
  tags?: string[];
}

export interface LeadSheetFilesStatusDto {
  hasMainFile: boolean;
  hasAudioPreview: boolean;
  hasThumbnail: boolean;
  mainFileUrl?: string;
  audioPreviewUrl?: string;
  thumbnailUrl?: string;
  uploadedAt?: Date;
}

export interface FileUploadResult {
  fileId: string;
  objectKey: string;
  fileName: string;
  contentType: string;
  size: number;
  downloadUrl: string;
  uploadedAt: Date;
}

export interface PresignedUploadResponse {
  fileId: string;
  uploadUrl: string;
  objectKey: string;
  expiresAt: Date;
  confirmUploadUrl: string;
  instructions: string;
}

export interface CreateLeadSheetWithUploadRequest {
  title: string;
  composer: string;
  genre: string;
  keySignature: string;
  difficulty: string;
  price: number;
  description?: string;
  requiresMainFile: boolean;
  requiresAudioPreview?: boolean;
  requiresThumbnail?: boolean;
}