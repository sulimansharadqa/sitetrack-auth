import { ComponentFixture, TestBed } from '@angular/core/testing';
import { SnagList } from './snag-list';

describe('SnagList', () => {
  let component: SnagList;
  let fixture: ComponentFixture<SnagList>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SnagList],
    }).compileComponents();

    fixture = TestBed.createComponent(SnagList);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('projectId', '1');
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
