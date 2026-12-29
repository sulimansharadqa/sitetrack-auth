import { HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { TodayReports } from './today-reports';

describe('TodayReports', () => {
  it('offers a new report only for projects not reported today', async () => {
    await TestBed.configureTestingModule({ imports: [TodayReports] }).compileComponents();
    const fixture = TestBed.createComponent(TodayReports);
    fixture.detectChanges();
    TestBed.inject(HttpTestingController)
      .expectOne((r) => r.url.endsWith('/daily-reports/my/today'))
      .flush([
        { projectId: 1, projectName: 'A', submitted: false, reportId: null },
        { projectId: 2, projectName: 'B', submitted: true, reportId: 7 },
      ]);
    fixture.detectChanges();

    const links = [...fixture.nativeElement.querySelectorAll('a')].map((a: HTMLAnchorElement) => a.getAttribute('href'));
    expect(links).toEqual(['/projects/1/daily-reports/new', '/projects/2/daily-reports/7']);
  });
});