import { ComponentFixture, TestBed } from '@angular/core/testing';
import { SnagDetail } from './snag-detail';

describe('SnagDetail', () => {
  let component: SnagDetail;
  let fixture: ComponentFixture<SnagDetail>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SnagDetail],
    }).compileComponents();

    fixture = TestBed.createComponent(SnagDetail);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('projectId', '1');
    fixture.componentRef.setInput('snagId', '1');
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
