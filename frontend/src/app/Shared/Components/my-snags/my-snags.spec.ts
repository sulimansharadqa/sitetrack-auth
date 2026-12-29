import { HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MySnags } from './my-snags';

describe('MySnags', () => {
  it('splits assigned snags into critical and others', async () => {
    await TestBed.configureTestingModule({ imports: [MySnags] }).compileComponents();
    const fixture = TestBed.createComponent(MySnags);
    fixture.detectChanges();
    TestBed.inject(HttpTestingController)
      .expectOne((r) => r.url.endsWith('/Snags/my'))
      .flush([
        { id: 1, projectId: 1, title: 'A', location: 'L1', severity: 'Critical', status: 'Assigned' },
        { id: 2, projectId: 1, title: 'B', location: 'L2', severity: 'Minor', status: 'Assigned' },
        { id: 3, projectId: 1, title: 'C', location: 'L3', severity: 'Critical', status: 'Closed' },
      ]);
    fixture.detectChanges();

    expect(fixture.componentInstance.critical().map((s) => s.id)).toEqual([1]);
    expect(fixture.componentInstance.rest().map((s) => s.id)).toEqual([2]);
  });
});