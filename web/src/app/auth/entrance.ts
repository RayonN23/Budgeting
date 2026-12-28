import { Component, input } from '@angular/core';

/** The frame around signing in and creating an account: the form is tucked into the pocket from the logo. */
@Component({
  selector: 'app-entrance',
  template: `
    <main class="entrance">
      <img class="entrance__logo" src="logo.svg" alt="65 & Me" width="144" height="56" />
      <div class="pocket entrance__pocket">
        <div class="pocket__slip entrance__slip">
          <h1>{{ heading() }}</h1>
          <ng-content />
        </div>
        <div class="pocket__body entrance__other"><ng-content select="[other]" /></div>
      </div>
    </main>
  `,
})
export class Entrance {
  readonly heading = input.required<string>();
}
