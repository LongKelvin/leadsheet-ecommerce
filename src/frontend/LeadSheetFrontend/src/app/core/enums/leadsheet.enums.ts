// LeadSheet Enums matching backend domain model

export enum LeadSheetStatus {
  Draft = 'Draft',
  Ready = 'Ready', 
  Published = 'Published',
  Archived = 'Archived'
}

export enum Genre {
  Jazz = 'Jazz',
  Classical = 'Classical',
  Pop = 'Pop',
  Rock = 'Rock',
  Blues = 'Blues',
  Country = 'Country',
  Folk = 'Folk',
  Latin = 'Latin',
  Funk = 'Funk',
  Gospel = 'Gospel',
  RnB = 'R&B',
  Electronic = 'Electronic',
  WorldMusic = 'World Music',
  Other = 'Other'
}

export enum DifficultyLevel {
  Beginner = 'Beginner',
  Intermediate = 'Intermediate', 
  Advanced = 'Advanced',
  Expert = 'Expert'
}

export enum FileType {
  MainPdf = 'MainPdf',
  AudioPreview = 'AudioPreview',
  Thumbnail = 'Thumbnail'
}

export enum TimeSignature {
  Common = '4/4',
  Cut = '2/2',
  ThreeFour = '3/4',
  SixEight = '6/8',
  TwelveEight = '12/8',
  FiveFour = '5/4',
  SevenEight = '7/8'
}

// Key signatures with proper music theory notation
export const KeySignatures = [
  'C Major', 'G Major', 'D Major', 'A Major', 'E Major', 'B Major', 'F# Major',
  'Db Major', 'Ab Major', 'Eb Major', 'Bb Major', 'F Major',
  'A Minor', 'E Minor', 'B Minor', 'F# Minor', 'C# Minor', 'G# Minor', 'D# Minor',
  'Bb Minor', 'F Minor', 'C Minor', 'G Minor', 'D Minor'
] as const;

export type KeySignature = typeof KeySignatures[number];