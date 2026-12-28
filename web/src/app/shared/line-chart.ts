import { afterNextRender, Component, computed, DestroyRef, ElementRef, inject, input, signal } from '@angular/core';
import { formatScale } from '../core/money';
import { roundValues, scaleBetween } from './chart-scale';

export interface ChartPoint {
  readonly x: number;
  readonly y: number;
  /** What the tooltip says about the point, and what a screen reader reads out. */
  readonly title: string;
  readonly value: string;
  readonly notes: readonly string[];
}

export interface ChartTick {
  readonly x: number;
  readonly label: string;
  /** Draws a line up through the chart. */
  readonly isStrong: boolean;
}

export interface ChartMark {
  readonly x: number;
  readonly y: number;
  /** Empty when the mark is explained beside the chart. */
  readonly label: string;
  readonly isBad: boolean;
}

type Anchor = 'start' | 'middle' | 'end';

const HEIGHT = 320;
const TOP = 28;
const BOTTOM = 32;
const LEFT = 60;
const RIGHT = 12;
const GRID_ROWS = 4;

// About how wide the labels are drawn. Measuring each one would mean drawing the chart twice.
const LETTER_WIDTH = 7;
const LABEL_GAP = 12;
const LABEL_ABOVE = 12;

let nextId = 0;

/** One line over time. The arrow keys and the pointer both move along it. */
@Component({
  selector: 'app-line-chart',
  templateUrl: './line-chart.html',
  host: { class: 'chart' },
})
export class LineChart {
  readonly points = input.required<readonly ChartPoint[]>();
  readonly label = input.required<string>();
  readonly ticks = input<readonly ChartTick[]>([]);
  readonly marks = input<readonly ChartMark[]>([]);
  readonly band = input<{ readonly from: number; readonly to: number } | null>(null);
  /** For a value that stays the same until something changes it, such as a balance. */
  readonly isStepped = input(false);

  protected readonly height = HEIGHT;
  protected readonly plotTop = TOP;
  protected readonly plotBottom = HEIGHT - BOTTOM;
  protected readonly plotLeft = LEFT;
  protected readonly clipId = `chart-${nextId++}`;
  protected readonly width = signal(0);
  protected readonly active = signal<number | null>(null);

  protected readonly plotRight = computed(() => Math.max(LEFT + 1, this.width() - RIGHT));
  protected readonly rows = computed(() => roundValues(this.heights(), GRID_ROWS));

  protected readonly x = computed(() => {
    const points = this.points();
    return scaleBetween(points[0]?.x ?? 0, points.at(-1)?.x ?? 1, LEFT, this.plotRight());
  });

  protected readonly y = computed(() => {
    const rows = this.rows();
    return scaleBetween(rows[0] ?? 0, rows.at(-1) ?? 1, this.plotBottom, TOP);
  });

  protected readonly goesBelowZero = computed(() => this.heights().some((height) => height < 0));

  protected readonly line = computed(() => {
    const corners = this.points().map((point) => [this.x().position(point.x), this.y().position(point.y)] as const);
    return corners
      .map(([left, top], index) => {
        if (index === 0) {
          return `M${left} ${top}`;
        }
        return this.isStepped() ? `H${left}V${top}` : `L${left} ${top}`;
      })
      .join('');
  });

  protected readonly area = computed(() => {
    const floor = this.y().position(0);
    return `${this.line()}V${floor}H${LEFT}Z`;
  });

  protected readonly placedTicks = computed(() => {
    let taken = -Infinity;
    return this.ticks().map((tick) => {
      const position = this.x().position(tick.x);
      const width = tick.label.length * LETTER_WIDTH;
      const anchor = this.anchorAt(position, width);
      const start = position - width * { start: 0, middle: 0.5, end: 1 }[anchor];
      const isLabelled = start >= taken + LABEL_GAP;
      taken = isLabelled ? start + width : taken;
      return { ...tick, position, anchor, isLabelled };
    });
  });

  protected readonly placedMarks = computed(() =>
    this.marks().map((mark) => {
      const left = this.x().position(mark.x);
      const top = this.y().position(mark.y);
      const anchor = this.anchorAt(left, mark.label.length * LETTER_WIDTH);
      return { ...mark, left, top, anchor, labelTop: top - LABEL_ABOVE };
    }),
  );

  protected readonly cursor = computed(() => {
    const point = this.points()[this.active() ?? -1];
    if (!point) {
      return null;
    }
    const left = this.x().position(point.x);
    return { point, left, top: this.y().position(point.y), isPastMiddle: left > this.width() / 2 };
  });

  protected readonly spoken = computed(() => {
    const point = this.points()[this.active() ?? 0];
    return point ? [point.title, point.value, ...point.notes].join(', ') : '';
  });

  private readonly heights = computed(() => this.points().map((point) => point.y));

  constructor() {
    const element = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    const observer = new ResizeObserver(() => this.width.set(element.clientWidth));
    afterNextRender(() => observer.observe(element));
    inject(DestroyRef).onDestroy(() => observer.disconnect());
  }

  protected scaleLabel(value: number): string {
    return formatScale(value);
  }

  protected follow(event: PointerEvent): void {
    const plot = event.currentTarget as HTMLElement;
    this.active.set(this.nearest(event.clientX - plot.getBoundingClientRect().left));
  }

  protected move(event: KeyboardEvent): void {
    const last = this.points().length - 1;
    const now = this.active() ?? 0;
    const next: Readonly<Record<string, number>> = {
      ArrowLeft: Math.max(0, now - 1),
      ArrowRight: Math.min(last, now + 1),
      Home: 0,
      End: last,
    };
    const target = next[event.key];
    if (target !== undefined) {
      event.preventDefault();
      this.active.set(target);
    }
  }

  private nearest(left: number): number {
    const distances = this.points().map((point) => Math.abs(this.x().position(point.x) - left));
    return distances.indexOf(Math.min(...distances));
  }

  // A label in the middle of its mark would run off the chart near the edges.
  private anchorAt(position: number, width: number): Anchor {
    if (position - width / 2 < LEFT) {
      return 'start';
    }
    return position + width / 2 > this.width() ? 'end' : 'middle';
  }
}
