import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SnagService } from '../../../Core/Services/snag-service';
import { SnagDto } from '../../../Models/snag';
import { SiteDatePipe } from '../../../Shared/Pipes/site-date-pipe';

@Component({
  imports: [RouterLink, SiteDatePipe],
  selector: 'app-my-snags',
  styleUrl: './my-snags.css',
  templateUrl: './my-snags.html',
})
export class MySnags implements OnInit {
  private snagService = inject(SnagService);
  snags = signal<SnagDto[]>([]);

  ngOnInit(): void {
    this.snagService.getMine().subscribe((snags) => this.snags.set(snags));
  }
}
