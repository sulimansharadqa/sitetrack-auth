import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { EnvironmentProviders, Provider } from '@angular/core';
import { provideRouter } from '@angular/router';

// Used by every test: fake HTTP and an empty router.
const testProviders: (Provider | EnvironmentProviders)[] = [provideRouter([]), provideHttpClient(), provideHttpClientTesting()];

export default testProviders;