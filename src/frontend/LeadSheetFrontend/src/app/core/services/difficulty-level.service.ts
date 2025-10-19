import { Injectable } from '@angular/core';

export interface DifficultyLevel {
  value: number;
  label: string;
  description: string;
}

@Injectable({
  providedIn: 'root'
})
export class DifficultyLevelService {
  
  // Static difficulty levels matching backend enum:
  // Beginner = 1, Intermediate = 2, Advanced = 3, Professional = 4
  private readonly difficultyLevels: DifficultyLevel[] = [
    {
      value: 1,
      label: 'Beginner',
      description: 'Suitable for beginners with basic musical knowledge'
    },
    {
      value: 2,
      label: 'Intermediate',
      description: 'For players with some experience and moderate skill level'
    },
    {
      value: 3,
      label: 'Advanced',
      description: 'Challenging pieces requiring advanced technical skills'
    },
    {
      value: 4,
      label: 'Professional',
      description: 'Expert-level compositions for professional musicians'
    }
  ];

  /**
   * Get all difficulty levels
   */
  getDifficultyLevels(): DifficultyLevel[] {
    return [...this.difficultyLevels]; // Return a copy to prevent external modification
  }

  /**
   * Get difficulty level by value (enum number)
   */
  getDifficultyByValue(value: number): DifficultyLevel | undefined {
    return this.difficultyLevels.find(level => level.value === value);
  }

  /**
   * Get difficulty level label by value
   */
  getDifficultyLabel(value: number): string {
    const difficulty = this.getDifficultyByValue(value);
    return difficulty ? difficulty.label : 'Unknown';
  }

  /**
   * Get difficulty level description by value
   */
  getDifficultyDescription(value: number): string {
    const difficulty = this.getDifficultyByValue(value);
    return difficulty ? difficulty.description : 'Unknown difficulty level';
  }

  /**
   * Check if a difficulty value is valid
   */
  isValidDifficultyValue(value: number): boolean {
    return this.difficultyLevels.some(level => level.value === value);
  }
}