import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { DailyReportService } from '../../../Core/Services/daily-report-service';
import { TodayReportStatus } from '../../../Models/report';

@Component({
  imports: [RouterLink],
  selector: 'app-today-reports',
  styleUrl: './today-reports.css',
  templateUrl: './today-reports.html',
})
export class TodayReports implements OnInit {
  private reportService = inject(DailyReportService);
  items = signal<TodayReportStatus[]>([]);

  ngOnInit(): void {
    this.reportService.getMyToday().subscribe((items) => this.items.set(items));
  }
}