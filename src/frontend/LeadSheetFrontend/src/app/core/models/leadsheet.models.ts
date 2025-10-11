// LeadSheet Models and DTOs following backend architecture

import { LeadSheetStatus } from '../enums/leadsheet.enums';
// Import API client types with aliases to avoid conflicts
import { 
  Genre as ApiGenre, 
  Category as ApiCategory, 
  DifficultyLevel as ApiDifficultyLevel, 
  LicenseType as ApiLicenseType,
  LeadSheetStatus as ApiLeadSheetStatus,
  LeadSheetDto as ApiLeadSheetDto 
} from '../../api/leadsheet-client';

// Re-export API enums for service layer usage
export { Genre as ApiGenre, Category as ApiCategory, DifficultyLevel as ApiDifficultyLevel, LicenseType as ApiLicenseType } from '../../api/leadsheet-client';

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

// Mapping functions to convert between API enums and display strings
export class LeadSheetMapper {
  
  static genreToString(genre: ApiGenre): string {
    switch (genre) {
      case ApiGenre.Jazz: return 'Jazz';
      case ApiGenre.Classical: return 'Classical';
      case ApiGenre.Pop: return 'Pop';
      case ApiGenre.Rock: return 'Rock';
      case ApiGenre.Blues: return 'Blues';
      case ApiGenre.Country: return 'Country';
      case ApiGenre.Folk: return 'Folk';
      case ApiGenre.RnB: return 'R&B';
      case ApiGenre.Gospel: return 'Gospel';
      case ApiGenre.Latin: return 'Latin';
      case ApiGenre.Funk: return 'Funk';
      case ApiGenre.Fusion: return 'Fusion';
      case ApiGenre.Swing: return 'Swing';
      case ApiGenre.Bebop: return 'Bebop';
      case ApiGenre.BigBand: return 'Big Band';
      case ApiGenre.Contemporary: return 'Contemporary';
      case ApiGenre.Traditional: return 'Traditional';
      case ApiGenre.Other: return 'Other';
      default: return 'Unknown';
    }
  }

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
      composer: apiDto.composer || '',
      arranger: apiDto.arranger,
      genre: this.genreToString(apiDto.genre || ApiGenre.Jazz),
      keySignature: apiDto.keySignature || '',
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
      downloadCount: apiDto.downloadCount || 0,
      ratingAverage: apiDto.averageRating || 0,
      ratingCount: apiDto.ratingCount || 0,
      tags: [] // TODO: Add tags from API once available
    };
  }
}

export interface CreateDraftLeadSheetRequest {
  title: string;
  composer: string;
  arranger?: string;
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
  composer: string;
  arranger?: string;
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