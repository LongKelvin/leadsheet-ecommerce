// LeadSheet Models and DTOs following backend architecture

import { LeadSheetStatus } from '../enums/leadsheet.enums';
// Import API client types with aliases to avoid conflicts
import {
  DifficultyLevel as ApiDifficultyLevel,
  LicenseType as ApiLicenseType,
  LeadSheetStatus as ApiLeadSheetStatus,
  LeadSheetDto as ApiLeadSheetDto
} from '../../api/leadsheet-client';

// Re-export API enums for service layer usage
export { DifficultyLevel as ApiDifficultyLevel, LicenseType as ApiLicenseType } from '../../api/leadsheet-client';

export interface LeadSheetDto {
  id: string;
  title: string;

  // Reference data with IDs and names (matching backend LeadSheetDto)
  composerId?: string;
  composerName?: string;
  arrangerId?: string;
  arrangerName?: string;
  lyricistId?: string;
  lyricistName?: string;
  genreId?: string;
  genreName?: string;
  musicalKeyId?: string;
  musicalKeyName?: string;

  // Legacy fields for backward compatibility (will be deprecated)
  composer?: string;
  arranger?: string;
  genre?: string;
  keySignature?: string;
  tempo?: number;
  timeSignature?: string;
  difficulty: string;
  description?: string;
  price: number;
  currency: string;
  currencyInfo?: CurrencyDto;
  isFree: boolean;
  licenseType: string;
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
  pdfPreviewUrls?: { [key: string]: string }; // Page-level preview URLs (e.g., "page-1" => "url")

  // Statistics
  downloadCount: number;
  ratingAverage: number;
  ratingCount: number;

  // Tags
  tags: string[];
}

// Mapping functions to convert between API enums and display strings
export class LeadSheetMapper {

  // Note: Genre mapping removed - using dynamic reference data from API

  static difficultyToString(difficulty: ApiDifficultyLevel): string {
    switch (difficulty) {
      case ApiDifficultyLevel.Beginner: return 'Beginner';
      case ApiDifficultyLevel.Intermediate: return 'Intermediate';
      case ApiDifficultyLevel.Advanced: return 'Advanced';
      case ApiDifficultyLevel.Professional: return 'Professional';
      default: return 'Unknown';
    }
  }

  static statusToString(status: any): LeadSheetStatus {
    // Handle both numeric and string status values
    if (typeof status === 'number') {
      switch (status) {
        case 0: return LeadSheetStatus.Draft;
        case 1: return LeadSheetStatus.Ready;
        case 2: return LeadSheetStatus.Published;
        case 3: return LeadSheetStatus.Archived;
        default: return LeadSheetStatus.Draft;
      }
    }
    // Handle string values (fallback)
    return status as LeadSheetStatus || LeadSheetStatus.Draft;
  }

  static mapFromApi(apiDto: ApiLeadSheetDto): LeadSheetDto {
    return {
      id: apiDto.id || '',
      title: apiDto.title || '',

      // Reference data with IDs and names
      composerId: apiDto.composerId,
      composerName: apiDto.composerName,
      arrangerId: apiDto.arrangerId,
      arrangerName: apiDto.arrangerName,
      lyricistId: apiDto.lyricistId,
      lyricistName: apiDto.lyricistName,
      genreId: apiDto.genreId,
      genreName: apiDto.genreName,
      musicalKeyId: apiDto.musicalKeyId,
      musicalKeyName: apiDto.musicalKeyName,
      tempo: apiDto.tempo,
      timeSignature: apiDto.timeSignature,
      difficulty: this.difficultyToString(apiDto.difficulty || ApiDifficultyLevel.Beginner),
      description: apiDto.description,
      price: apiDto.price || 0,
      durationSeconds: apiDto.durationSeconds,
      status: this.statusToString(apiDto.status || ApiLeadSheetStatus.Draft),
      hasConfirmedFiles: true, // Default since not in API
      isPublished: apiDto.isPublished || false,
      publishedAt: apiDto.createdAt, // Use createdAt as fallback
      createdBy: apiDto.createdBy || '',
      createdAt: apiDto.createdAt || new Date(),
      updatedAt: apiDto.updatedAt || new Date(),
      version: apiDto.version || 1,
      mainFileId: apiDto.mainFile?.fileId,
      mainFileObjectKey: apiDto.mainFile?.objectKey,
      audioPreviewFileId: apiDto.audioPreview?.fileId,
      audioPreviewUrl: apiDto.audioPreviewUrl,
      thumbnailFileId: apiDto.thumbnail?.fileId,
      thumbnailUrl: apiDto.thumbnailUrl,
      pdfPreviewUrls: apiDto.pdfPreviewUrls || (apiDto as any).previewUrls || {},
      downloadCount: apiDto.downloadCount || 0,
      ratingAverage: apiDto.averageRating || 0,
      ratingCount: apiDto.ratingCount || 0,
      currency: apiDto.currency || 'USD',
      currencyInfo: apiDto.currencyInfo ? {
        id: apiDto.currencyInfo.id || '',
        code: apiDto.currencyInfo.code || '',
        symbol: apiDto.currencyInfo.symbol || '',
        name: apiDto.currencyInfo.name || '',
        decimalPlaces: apiDto.currencyInfo.decimalPlaces || 2,
        isActive: apiDto.currencyInfo.isActive || true,
        createdAt: apiDto.currencyInfo.createdAt,
        updatedAt: apiDto.currencyInfo.updatedAt
      } : undefined,
      isFree: apiDto.isFree || false,
      licenseType: typeof apiDto.licenseType === 'string' ? apiDto.licenseType : (apiDto.licenseType?.toString() || 'personal'),
      tags: [] // TODO: Add tags from API once available
    };
  }
}

// Core models for leadsheet management
// Supports draft workflow and file association patterns

import { CurrencyDto } from './currency.models';

export interface CreateDraftLeadSheetRequest {
  title: string;
  description?: string;
  composerId?: string;
  arrangerId?: string;
  genreId?: string;
  musicalKeyId?: string;
  tempo?: number;
  timeSignature?: string;
  difficulty: string;
  durationSeconds?: number;
  price: number;
  currency?: string;
  licenseType?: string;
}

export interface CreateLeadSheetRequest {
  title: string;
  composer?: string; // Optional display name for UI
  composerId: string; // Required musician ID
  arranger?: string; // Optional display name for UI
  arrangerId?: string; // Optional musician ID
  genreId: string; // Use genre ID instead of string
  musicalKeyId: string; // Use musical key ID instead of keySignature string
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
  composer?: string; // Optional display name for UI
  composerId: string; // Required musician ID
  arranger?: string; // Optional display name for UI
  arrangerId?: string; // Optional musician ID
  genreId: string; // Use genre ID instead of string
  musicalKeyId: string; // Use musical key ID instead of keySignature string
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
  genreId: string; // Use genre ID instead of string
  musicalKeyId: string; // Use musical key ID instead of keySignature string
  difficulty: string;
  price: number;
  description?: string;
  requiresMainFile: boolean;
  requiresAudioPreview?: boolean;
  requiresThumbnail?: boolean;
}
