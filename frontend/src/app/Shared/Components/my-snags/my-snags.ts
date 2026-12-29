import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SnagService } from '../../../Core/Services/snag-service';
import { SnagDto } from '../../../Models/snag';

@Component({
  imports: [NgTemplateOutlet, RouterLink],
  selector: 'app-my-snags',
  styleUrl: './my-snags.css',
  templateUrl: './my-snags.html',
})
export class MySnags implements OnInit {
  private snagService = inject(SnagService);
  private snags = signal<SnagDto[]>([]);

  // Only "Assigned" still needs work from me. Fixed and Closed wait for the manager.
  private todo = computed(() => this.snags().filter((s) => s.status === 'Assigned'));
  critical = computed(() => this.todo().filter((s) => s.severity === 'Critical'));
  rest = computed(() => this.todo().filter((s) => s.severity !== 'Critical'));

  readonly severityIcons = { Minor: 'i-sev1', Major: 'i-sev2', Critical: 'i-sev3' };
  // ng-template variables have no type.
  asSnag = (snag: SnagDto) => snag;

  ngOnInit(): void {
    this.snagService.getMine().subscribe((snags) => this.snags.set(snags));
  }
}