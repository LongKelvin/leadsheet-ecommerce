import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-leadsheet-workspace',
  standalone: true,
  templateUrl: './leadsheet-workspace.component.html',
  styleUrls: ['./leadsheet-workspace.component.css'],
  imports: [CommonModule, RouterOutlet]
})
export class LeadsheetWorkspaceComponent {
  constructor() {}
}