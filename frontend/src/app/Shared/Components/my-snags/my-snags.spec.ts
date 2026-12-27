import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MySnags } from './my-snags';

describe('MySnags', () => {
  let component: MySnags;
  let fixture: ComponentFixture<MySnags>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [MySnags],
    }).compileComponents();

    fixture = TestBed.createComponent(MySnags);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
