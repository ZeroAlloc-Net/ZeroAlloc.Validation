# Changelog

## [3.2.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v3.1.0...v3.2.0) (2026-12-24)


### Features

* nested validators write into the parent's failure buffer ([34f823b](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/34f823bd760db09a7e5e9ee49f8cc626c5eef91d))


### Bug Fixes

* compile models with several value-type nested members ([34f823b](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/34f823bd760db09a7e5e9ee49f8cc626c5eef91d))

## [3.1.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v3.0.2...v3.1.0) (2026-12-24)


### Features

* **generator:** opt in to a lazy Default validator for manual validation ([#448](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/448)) ([eb99be4](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/eb99be44fa485bded9372194a99289847b196138))


### Bug Fixes

* give every Matches rule on a property its own regex field ([#440](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/440)) ([e75cee3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/e75cee39413bdd3701c1031a0a4f2bad654aeddd))

## [3.0.2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v3.0.1...v3.0.2) (2026-12-12)


### Bug Fixes

* **deps:** split .NET runtime packages per target framework ([185679a](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/185679aabee9a094caf45f49f06134dd6cebf038))

## [3.0.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v3.0.0...v3.0.1) (2026-11-22)


### Bug Fixes

* build the generators against Roslyn 5.0 so every .NET 10 SDK loads them ([#415](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/415)) ([2850fe2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/2850fe2ed9334c1217f00d250dfd6d9d9149241d))

## [3.0.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v2.6.1...v3.0.0) (2026-11-22)


### ⚠ BREAKING CHANGES

* a validation pipeline behavior must now take the validator as state, with Handle declared over TModel and TState, the state as its second parameter and next receiving it, in both the sync and async forms; ZeroAlloc.Pipeline.Generators 2.0.0 is required and the generator package no longer ships ZeroAlloc.Pipeline.dll, and ZV0041 reports a behavior still on the old shape. See the Behaviour change section of the PR for migration steps.
* net8.0 and net9.0 assets are no longer shipped, so target net10.0 or later; ZV0035, a [PipelineBehavior] type that does not implement IPipelineBehavior, is now an error instead of a warning. See the Behaviour change section of PR #411 for the migration steps.

### Features

* emit every behavior chain with static lambdas so no delegate is allocated per call ([6ee8116](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/6ee8116cefb88112b4de50e7c939fe5b9880071b))
* pass the validator as pipeline state and drop EmitCachedChain ([6ee8116](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/6ee8116cefb88112b4de50e7c939fe5b9880071b))
* read nested validators through the pipeline state instead of cached delegate fields ([6ee8116](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/6ee8116cefb88112b4de50e7c939fe5b9880071b))
* report ZV0041 when a pipeline behavior has no Handle method of the validation shape ([6ee8116](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/6ee8116cefb88112b4de50e7c939fe5b9880071b))
* target net10.0 and net11.0, drop net8.0 and net9.0 ([66060a9](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/66060a989f36d6ae23987fed600433674217b00d))


### Bug Fixes

* report ZV0035 as an error instead of a warning ([66060a9](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/66060a989f36d6ae23987fed600433674217b00d))
* stop declaring the __validateNext cache fields in generated validators ([6ee8116](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/6ee8116cefb88112b4de50e7c939fe5b9880071b))

## [2.6.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v2.6.0...v2.6.1) (2026-11-16)


### Bug Fixes

* embed PDBs so Go to Definition shows the package source ([#402](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/402)) ([5f1a328](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/5f1a328b2510f2b3133876acab498469f24dd601))

## [2.6.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v2.5.0...v2.6.0) (2026-11-11)


### Features

* add .NET 11 support ([#386](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/386)) ([ca14e48](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/ca14e48be79cff17e8788dfbe0a1530704ac377b))


### Documentation

* add context7.json to claim the library on Context7 ([#383](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/383)) ([c1a0bcf](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/c1a0bcff5d540b15972bbb85d5748d4683f6c921))

## [2.5.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v2.4.0...v2.5.0) (2026-10-30)


### Features

* length rules count the items of a collection ([#373](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/373)) ([32bc623](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/32bc6236ab1e7f3cfea3a2e117cb09df00df837d)), closes [#369](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/369)

## [2.4.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v2.3.5...v2.4.0) (2026-10-30)


### Features

* count length rules in code points on request and report unmeasurable values as ZV0040 ([#370](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/370)) ([153db82](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/153db82396e765b6d46e4d7eebfc85453cc817ab)), closes [#361](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/361)

## [2.3.5](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v2.3.4...v2.3.5) (2026-10-29)


### Bug Fixes

* comparison rules reject NaN ([#367](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/367)) ([63f3dc0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/63f3dc02f74dd4b1e6554a477456cbb901c9a77e)), closes [#360](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/360)

## [2.3.4](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v2.3.3...v2.3.4) (2026-10-21)


### Documentation

* re-run the benchmarks against FluentValidation 12.2.0, pinned ([#355](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/355)) ([cec11d2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/cec11d25b92ae2d0dad4c3d96ff5348b75212c71))

## [2.3.3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v2.3.2...v2.3.3) (2026-10-16)


### Documentation

* rewrite the readme as a product page ([#339](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/339)) ([7c6c7e4](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/7c6c7e47202efa705a99bea1e168494672fddefb))

## [2.3.2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v2.3.1...v2.3.2) (2026-10-15)


### Documentation

* label the FluentValidation 11 benchmark numbers as historical ([#332](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/332)) ([d7bd79c](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/d7bd79c9dd43c8557142836bb8841794753cdcda))
* publish benchmark speed as same-run ratios only ([#336](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/336)) ([387a68b](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/387a68bf4ee37b5f2e897249380cb9e51ffd8339))
* re-run the benchmarks against fluentvalidation 12 ([#335](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/335)) ([eab0a6f](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/eab0a6f07d5e1caf3304a9f5e2ac93ff0cf0d6bf)), closes [#330](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/330)


### Tests

* move hand-rolled allocation measurements onto AllocationGate ([#334](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/334)) ([b70f0af](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/b70f0af2710a64e9e96dec7c40f65cee8cb17d98)), closes [#331](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/331)

## [2.3.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v2.3.0...v2.3.1) (2026-10-12)


### Code Refactoring

* remove NetFabric.Hyperlinq.Analyzer ([#324](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/324)) ([a5935eb](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/a5935eb68c1fba7f68ec8d1893274b0f9a3b9cd4))

## [2.3.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v2.2.1...v2.3.0) (2026-10-11)


### Features

* report [IsInEnum] on a value that is not an enum as ZV0039 ([#320](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/320)) ([0189c0b](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/0189c0ba84e21a45cf39c55f249da4be312e3f47)), closes [#318](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/318)

## [2.2.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v2.2.0...v2.2.1) (2026-10-11)


### Performance Improvements

* stop [PrecisionScale], [IsInEnum] and the MVC filter allocating per call ([#317](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/317)) ([e0259dd](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/e0259dd62141d061f65aa06850ba253cfd5f7a55)), closes [#316](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/316)

## [2.2.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v2.1.0...v2.2.0) (2026-10-10)


### Features

* mark the Validation packages as AOT-compatible ([#313](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/313)) ([79e4e65](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/79e4e65203e21c39341651808b0ac828e12fbc53))

## [2.1.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v2.0.3...v2.1.0) (2026-09-30)


### Features

* add async custom rule attributes via AsyncValidationAttribute&lt;T&gt; ([#296](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/296)) ([d930ad9](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/d930ad9b8a650381479c601d42563388bb8ec8da)), closes [#202](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/202)
* **generator:** generate validators for generic [Validate] models ([#302](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/302)) ([4ce648e](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/4ce648e190f311f04a8e9c6ef1b218a550314a21))
* **generator:** register closings of generic models through generated helpers ([#307](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/307)) ([2dda86b](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/2dda86b985f5aa74642baf3a38b9f71259ce694d))
* **generator:** validate generic closings as ASP.NET Core action arguments ([#308](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/308)) ([a53c8b6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/a53c8b6d8da564e8134f04468ec134920e221974)), closes [#238](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/238)


### Bug Fixes

* [IsInEnum] on a single-property value object checks the unwrapped enum ([#304](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/304)) ([126ad38](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/126ad38eca6efd881c03ba18a63ec94871abae18)), closes [#300](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/300)
* **generator:** report a [PipelineBehavior] type without IPipelineBehavior as ZV0035 ([#293](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/293)) ([69c3dab](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/69c3dab853c166042b607a2f3fd566bb4f406bdf)), closes [#288](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/288)
* **generator:** report diagnostics once for a usage on a plain base type ([#292](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/292)) ([824d37d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/824d37d61e072f47a18c41c2fd47423154848d35)), closes [#290](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/290)
* **generator:** report ZV0011, ZV0012 and ZV0018 once for a property of a validated base type ([da9610c](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/da9610c99ff28617b7865f78bcf3493eabb28671))
* **generator:** report ZV0016 and ZV0022 once for a rule on a validated base type ([da9610c](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/da9610c99ff28617b7865f78bcf3493eabb28671))
* pipeline behaviors on a model with nested validators no longer fail with CS8821 ([#297](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/297)) ([3f6ac31](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/3f6ac3134e70c8a4cafa8b394e8bdca65796d21a)), closes [#294](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/294)
* report a generic model's type parameter named like a validator member as ZV0029 ([#305](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/305)) ([6823087](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/68230879cde62d5162cf20112c819be6742f0a82))


### Performance Improvements

* cache pipeline behavior delegates of validators with nested validators ([#306](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/306)) ([1a04104](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/1a04104b1d457354da007b450ae5b6c194c999b6)), closes [#298](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/298)


### Documentation

* design generic [Validate] model support ([#295](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/295)) ([3672a80](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/3672a801b1c3a5f209a2946bf04f4ee72d1bf72d))

## [2.0.3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v2.0.2...v2.0.3) (2026-09-30)


### Bug Fixes

* **generator:** let a null string pass the numeric comparison rules instead of reading it as 0 ([838e4fe](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/838e4fe56c05e873f5375479daaab185f79df98c))
* **generator:** let null pass [EmailAddress] and [Matches] ([#286](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/286)) ([d51563d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/d51563d6eaa34b86f823ac2c2b2fdf22ab7c295a)), closes [#280](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/280)
* **generator:** make When and Unless guard a rule's whole condition ([#287](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/287)) ([c7eb179](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/c7eb179fa77bee2518de1066108fe4cbba83f0fd)), closes [#282](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/282)
* **generator:** report numeric comparison rules on types that are not numbers as ZV0033 ([838e4fe](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/838e4fe56c05e873f5375479daaab185f79df98c))
* **generator:** report ZV0020, ZV0021 and ZV0023 once for a rule on a validated base type ([838e4fe](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/838e4fe56c05e873f5375479daaab185f79df98c))

## [2.0.2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v2.0.1...v2.0.2) (2026-09-28)


### Bug Fixes

* **generator:** let null pass the comparison rules instead of reading it as 0 ([#281](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/281)) ([dfdd622](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/dfdd62288bf6790e38ecfb3f3f7b382f3ffb4982)), closes [#276](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/276)
* handle a nullable enum in [IsInEnum] ([8fd3c96](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/8fd3c96b6377e8ed1f4011dcaf114a22034a392f))


### Tests

* cover value types in the AOT smoke ([8fd3c96](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/8fd3c96b6377e8ed1f4011dcaf114a22034a392f))

## [2.0.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v2.0.0...v2.0.1) (2026-09-27)


### Bug Fixes

* **ci:** pack the local feed before testing in the release and rescue workflows ([#260](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/260)) ([862e6f5](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/862e6f5964e6240a237e58c465cb0c6c84b213da))
* **generator:** leave argument errors on partial models to the final compilation ([#263](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/263)) ([f5cadc3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/f5cadc371ef49752a471d0727d2240df0d8d78ea))
* **generator:** leave out obsolete-as-error nested and collection properties ([#270](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/270)) ([9f19c7f](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/9f19c7fbc7b1de4909e1c8fe45bf61811bedf778)), closes [#267](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/267)
* **generator:** leave out rule calls that raise CS0619 instead of leaking it ([#268](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/268)) ([f229a2d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/f229a2d914f4aa9188921d0a5674af84682f7834)), closes [#265](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/265)
* **generator:** mirror obsolete-property warnings from built-in rules too ([#264](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/264)) ([3ad85dd](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/3ad85dd2eb0dad4644d8aceca8b9123ec6526411))


### Performance Improvements

* **generator:** keep generator pipelines equatable so unchanged validators stay cached ([#266](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/266)) ([4318368](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/43183688c906abdff81af1b560c1989a2d1d9ace)), closes [#209](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/209)
* **generator:** read no-argument call warnings from the per-call probe ([#273](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/273)) ([5e304ee](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/5e304eef568a8c7c9efab57863b116f75e709bb3)), closes [#256](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/256)


### Code Refactoring

* replace ErrorProne.NET with the readonly-struct IDE rules ([#272](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/272)) ([2c2c75d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/2c2c75d82959ef7a44d2ec55454bbe8c1d44247b)), closes [#248](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/248)


### Documentation

* **generator:** document ZV0028/ZV0030 cross-generator limits from [#262](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/262) ([#269](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/269)) ([06af586](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/06af5869a5b28cc8f1b153ba31f62b612e183ea1))

## [2.0.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.7.8...v2.0.0) (2026-09-26)


### ⚠ BREAKING CHANGES

* **generator:** generated validator constructors take ValidatorFor<TNested> for nested and collection [Validate] properties instead of the concrete nested validator. Remove hand-written registrations of nested validators by concrete type; code that names the constructor parameter types must switch to ValidatorFor<T>. See docs/migrating-to-v2.md.
* **generator:** a rule on a base-type property with no getter, or on a private or protected static base property, was dropped with a ZV0017 warning and now fails the build with ZV0027. Move the rule to a readable instance property or remove it.
* **generator:** a private nested [Validate] type used to compile because nothing was generated for it. It now fails the build with ZV0025. Make the type and every type containing it internal or public, and drop the file modifier from a file-local one.
* **generator:** a private or protected static base-type method used as a [CustomValidation] method or named by When or Unless was dropped with a ZV0017 warning and now fails the build with ZV0028. Make it a public or internal instance method, or remove the rule.
* a ValidationAttribute subclass that does not derive from ValidationAttribute<T> now fails the build with ZV0020; it was previously ignored without a diagnostic, so the property was never validated. ZV0021, ZV0023 and ZV0024 are new errors: ZV0024 reports a validation attribute on a field or parameter, which the generator does not read.
* **generator:** ZeroAllocOptionsValidationExtensions and InternalZeroAllocOptionsValidationExtensions moved from the global namespace into ZeroAlloc.Validation.Options. Callers relying on the old global-namespace lookup need to add `using ZeroAlloc.Validation.Options;` to any file that calls ValidateWithZeroAlloc.
* a project referencing both ZeroAlloc.Validation and ZeroAlloc.Validation.Generator directly, previously the documented and required combination, now fails to build with ZV9001. Remove the ZeroAlloc.Validation.Generator PackageReference; ZeroAlloc.Validation carries it now.

### Features

* bundle the generator into ZeroAlloc.Validation and drop it as a separate install ([#198](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/198)) ([7747fbe](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/7747fbe71b266e9ad928b895a3f7c879a95416d8))
* **generator:** add opt-in internal validators via ZeroAllocGeneratedAccessibility ([#201](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/201)) ([69693b1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/69693b18c91147c7f11b8f0183a7c7445c4ae494)), closes [#193](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/193)
* **generator:** move options validation extensions out of the global namespace ([#200](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/200)) ([c69c741](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/c69c7416c5d819ea9eac94753431c82ee422f692)), closes [#193](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/193)
* **generator:** warn when [RuleMessage] is on a class that is not a custom rule ([#225](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/225)) ([eec7a8d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/eec7a8da50414509a1b7aa45df2a996fd51c2a80)), closes [#210](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/210)
* support user-defined rule attributes via ValidationAttribute&lt;T&gt; ([#217](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/217)) ([17e26c7](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/17e26c7fff0f900ef5b3f11760e5690e0525ad11)), closes [#196](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/196) [#205](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/205) [#206](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/206)


### Bug Fixes

* **generator:** escape keyword identifiers and report colliding validator names ([#250](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/250)) ([e062777](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/e0627776fba9ee3fd9178396a73af1dcf7c9468a)), closes [#242](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/242) [#220](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/220)
* **generator:** generate validators for [Validate] models nested in other types ([#222](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/222)) ([6d9858b](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/6d9858b0d0f3ff201413e3417b302b79f0986c26)), closes [#207](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/207)
* **generator:** honour InternalsVisibleTo and inherited [CustomValidation] on overrides ([#245](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/245)) ([22c829d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/22c829db54a258b26a0b58ac44bb9d798d85b591)), closes [#227](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/227) [#240](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/240)
* **generator:** mirror rule call warnings as ZV0032 and keep generated calls warning-free ([#257](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/257)) ([f9e42d8](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/f9e42d81fb6af33873f8e739f520494df705eb72))
* **generator:** name and locate diagnostics accurately ([#249](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/249)) ([4a1e716](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/4a1e71650a6ce84b92c7c0dcb2149d94d8038257)), closes [#214](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/214) [#215](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/215) [#221](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/221) [#235](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/235) [#236](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/236)
* **generator:** only fire ZV0016 when a rule needs auto-unwrap ([#223](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/223)) ([aade834](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/aade8343eca37a6250656071c56a7c1d1cacdd94)), closes [#203](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/203)
* **generator:** report a [Validate] type the generated validator cannot reach as ZV0025 ([#228](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/228)) ([bc0c8f2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/bc0c8f2df3d05bd13edcd07381cdedbfe211b893)), closes [#216](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/216)
* **generator:** report a generic [Validate] model as ZV0029 ([#239](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/239)) ([322e328](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/322e3289d601596000c20953fefe862627e4b438)), closes [#219](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/219) [#238](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/238)
* **generator:** report methods the validator cannot call as ZV0028 ([#234](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/234)) ([703ccc5](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/703ccc5e9663f5774eecb86ec02048c46882cfc7))
* **generator:** report rules on properties the validator cannot read as ZV0027 ([#230](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/230)) ([3266d1d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/3266d1d362b74325d065bdc0187cf4c9be82993a))
* **generator:** report zv0015 at the colliding behavior's attribute ([#252](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/252)) ([3596679](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/35966798b843b44e19cf056f8d3c79500120d5c9)), closes [#247](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/247)
* **generator:** report zv0024 and zv0013 once across a base type walk ([#237](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/237)) ([88a0dc8](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/88a0dc87d0c405ed5d62a8026bf4aab500b06d3a)), closes [#229](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/229) [#232](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/232)
* **generator:** resolve rule method calls as the compiler does and report unusable ones ([#244](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/244)) ([6993da8](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/6993da87c3d7c5f1f2a09e7994ecb93d876ab7f8)), closes [#231](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/231) [#233](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/233)
* **generator:** share generator test helper, real assertions, scoped EPS06/HLQ004 ([#251](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/251)) ([2610ba4](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/2610ba41bb99e491fea5e1b13291c4a574e3365b)), closes [#211](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/211) [#212](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/212) [#213](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/213) [#224](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/224)
* **generator:** substitute each message placeholder exactly once ([#218](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/218)) ([d5cc256](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/d5cc2566e527b8facbc7abf72d34d52de665dc5a)), closes [#204](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/204)
* **generator:** take nested validators as ValidatorFor in generated constructors ([#254](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/254)) ([3392b5b](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/3392b5bdc1efaaca2350ee15ddd36f0278a6c01c))
* mark released analyzer rules and public api as shipped and automate the move ([#253](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/253)) ([caeb6d1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/caeb6d127da8568f1178ca14b7823cc8d9b2cc09))

## [1.7.8](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.7.7...v1.7.8) (2026-09-24)


### Tests

* share one packed feed across PackSmoke classes and bound each command ([#191](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/191)) ([daf19b7](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/daf19b726e28242187553fd7deb7143157230586))

## [1.7.7](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.7.6...v1.7.7) (2026-09-24)


### Bug Fixes

* ship the AspNetCore generator in ZeroAlloc.Validation.AspNetCore and emit it for records ([#189](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/189)) ([b7d85a8](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/b7d85a8a707a2c314c9a8cfe4519981bb3f7fdea)), closes [#188](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/188)

## [1.7.6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.7.5...v1.7.6) (2026-09-24)


### Bug Fixes

* ship the options generator in ZeroAlloc.Validation.Options and emit it for records ([#185](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/185)) ([77d511a](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/77d511a3e3608e1d5171200eeb47a3b5f1cd555b))

## [1.7.5](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.7.4...v1.7.5) (2026-09-21)


### Bug Fixes

* emit AddZeroAllocValidators for records and ship the generator as an analyzer ([#175](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/175)) ([f3b3328](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/f3b33282509156b322873d530faa5387dbfc4686))

## [1.7.4](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.7.3...v1.7.4) (2026-09-20)


### Bug Fixes

* pack every src package instead of a hardcoded list ([#170](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/170)) ([21083e6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/21083e626c25cf145315d77e31209aa80b8ad208))

## [1.7.3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.7.2...v1.7.3) (2026-09-20)


### Bug Fixes

* **ci:** pin the SDK floor at the .NET 10 GA band, not the newest patch ([#167](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/167)) ([672ea7a](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/672ea7a292e4cca16ff1eb2f0edd1ab0539947d3))

## [1.7.2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.7.1...v1.7.2) (2026-09-20)


### Bug Fixes

* declare current sibling package versions ([#165](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/165)) ([5df780a](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/5df780ace588ccf9826824e03ba1ca37fa111bdd))

## [1.7.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.7.0...v1.7.1) (2026-09-19)


### Bug Fixes

* **ci:** stamp the assembly version when publishing from a manifest ([#160](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/160)) ([8839e09](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/8839e090d6a2da92a9f689ecbcc4a6823de71e16))

## [1.7.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.6.0...v1.7.0) (2026-09-12)


### Features

* **generator:** class-level [StopOnFirstFailure] and duplicate-attribute warning ([#145](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/145)) ([18cf9c8](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/18cf9c853e663c133abaa062bb0387c1d7200d4e))


### Bug Fixes

* **generator:** guard length rules against null instead of dereferencing ([#148](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/148)) ([aed590c](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/aed590cc74042236442257d06af6acf5c00e3a8b)), closes [#146](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/146)

## [1.6.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.5.9...v1.6.0) (2026-09-11)


### Features

* **generator:** allow [CustomValidation] to return an array or span ([#142](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/142)) ([b93764d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/b93764d28499dd6338f2db4416020258e496f1c7)), closes [#135](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/135)

## [1.5.9](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.5.8...v1.5.9) (2026-09-11)


### Performance Improvements

* **generator:** pool the flat path's failure buffer ([#136](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/136)) ([588a4e7](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/588a4e7a5184452c5a2432b6b4312faa847d20cf))
* **generator:** stop boxing the enumerator for interface-typed collections ([#137](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/137)) ([526ea9b](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/526ea9bb03f35825dafc39f1302c40161780389a))

## [1.5.8](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.5.7...v1.5.8) (2026-09-11)


### Performance Improvements

* **generator:** return single failures directly under model-level fail-fast ([#133](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/133)) ([78e3f03](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/78e3f03b7f2b88fd3fd50905e799a1d3bd5c1fda)), closes [#129](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/129)

## [1.5.7](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.5.6...v1.5.7) (2026-09-11)


### Bug Fixes

* **generator:** validate rules declared on base types ([#131](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/131)) ([d5929c1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/d5929c1c0a3ff307609b6d9e2f2f55e23f266dd4)), closes [#130](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/130)

## [1.5.6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.5.5...v1.5.6) (2026-08-09)


### Bug Fixes

* **tests:** satisfy MA0002/MA0074 introduced by Meziantou.Analyzer 3.0.139 ([#77](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/77)) ([76e52a6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/76e52a6fdd7ad6147fc6d4d2e2280ab796bc5c84))

## [1.5.5](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.5.4...v1.5.5) (2026-08-07)


### Bug Fixes

* **ci:** remove the duplicate release workflow ([#65](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/65)) ([d238dbc](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/d238dbc748b6c156fe0ea52f15dec95ddafe6b9e))

## [1.5.4](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.5.3...v1.5.4) (2026-08-07)


### Bug Fixes

* **generator:** document generated public members instead of suppressing CS1591 ([#56](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/56)) ([6b6009a](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/6b6009a4010a3012ee4745f88063fe971134e253)), closes [#55](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/55)

## [1.5.3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.5.2...v1.5.3) (2026-05-28)


### Performance Improvements

* **generator:** compile [Matches] regex with RegexOptions.Compiled ([#52](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/52)) ([6be2ddf](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/6be2ddf26aaa3378e9549af492382cead1a611e1))

## [1.5.2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.5.1...v1.5.2) (2026-05-28)


### Documentation

* **backlog:** file B4 — extend aot-smoke for ValidateWith / nested / cross-property paths ([#49](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/49)) ([9f97345](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/9f973452fc207ad41fa4aacaa0be767bfed7861d))

## [1.5.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.5.0...v1.5.1) (2026-05-27)


### Documentation

* **backlog:** mark B1 shipped (1.5.0) ([238323d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/238323d649ae855e4c6dab9765495dcab016b4f2))

## [1.5.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.4.1...v1.5.0) (2026-05-27)


### Features

* **generator:** unwrap [ValueObject] properties in built-in validators ([#46](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/46)) ([e44690f](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/e44690f50757a0fd4d26d7371e4c70e0ba9d0968))

## [1.4.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.4.0...v1.4.1) (2026-05-27)


### Bug Fixes

* **generator:** skip is-not-null on value-type nested validators ([#45](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/45)) ([71d0b95](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/71d0b95b17590ca0664df4840478565301ee84d7))


### Documentation

* **backlog:** mark B2 shipped (1.4.0) ([5154fbb](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/5154fbb32b546f81fda130c9d072ff216368c248))

## [1.4.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.3.0...v1.4.0) (2026-05-27)


### Features

* **generator:** [Validate] now accepts struct and record struct ([#42](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/42)) ([8e00948](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/8e00948fe0a1eb260954c4d33e8e95bae4afe772))

## [1.3.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.2.0...v1.3.0) (2026-05-13)


### Features

* **generator:** [NotEmpty] now supports arrays, collections, Span, Memory, Guid ([#40](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/40)) ([0415d53](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/0415d53060c5f27b0bacf31529fbb37d2e0f4485))

## [1.2.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.1.2...v1.2.0) (2026-05-13)


### Features

* **generator:** accept record declarations on top of class ([#38](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/38)) ([990f5de](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/990f5de803f46966c3b95fde32c7ed8d6396333a))

## [1.1.2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.1.1...v1.1.2) (2026-05-13)


### Documentation

* **performance:** add BENCH sentinels for template aggregator import ([#35](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/35)) ([b98e0bc](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/b98e0bcf77d3e8b8d33236b93eb2fc698b9933cc))

## [1.1.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.1.0...v1.1.1) (2026-05-12)


### Bug Fixes

* **readme:** absolute GitHub URLs so nuget.org links resolve ([#33](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/33)) ([eea3e84](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/eea3e84d077c99e8695a4e346658f6d482d9376a))

## [1.1.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v1.0.0...v1.1.0) (2026-05-01)


### Features

* lock public API surface (PublicApiAnalyzers + api-compat gate) ([#25](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/25)) ([9613e27](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/9613e27b6f1639c6d05e87c1fa08f1084e82ebb1))

## [1.0.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v0.2.3...v1.0.0) (2026-04-28)


### Miscellaneous Chores

* **release:** promote to 1.0.0 stability milestone ([c52c0a9](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/c52c0a9a96bc159192824481e86b32934e5986aa))

## 1.0.0

Stability milestone — public API of `ZeroAlloc.Validation` is now considered stable. Bundles PR #20 (CI: publish ZeroAlloc.Validation.Inject and ZeroAlloc.Validation.Options to NuGet). This release marks the transition out of pre-1.0 SemVer.

## [0.2.3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v0.2.2...v0.2.3) (2026-03-22)


### Bug Fixes

* correct dotnet-version format (10.0.x not net10.0) ([9eb6954](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/9eb695490333939a13504e87a60e8d673401f53b))

## [0.2.2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v0.2.1...v0.2.2) (2026-03-19)


### Bug Fixes

* update PackageProjectUrl and trigger CI on release-please branches ([427fd4c](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/427fd4ca4c321e66e63bdd9d7ed3478196e4711e))
* update PackageProjectUrl to docs site ([1725caa](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/1725caa1b74ee2eba746b724e4e5fcdaa732cf7c))
* update PackageProjectUrl to docs site ([ddffeee](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/ddffeeeaea597458505508f4011a31d59ae8558a))

## [0.2.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v0.2.0...v0.2.1) (2026-03-18)


### Documentation

* add slug to getting-started for root URL routing ([1cc740d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/1cc740d6d0ee0c4083f4a502b10347d854f9aedf))
* add slug to getting-started for root URL routing ([10eaefc](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/10eaefc5a8b6cbc4ad35606364ee61c744cb48f4))

## [0.2.0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v0.1.2...v0.2.0) (2026-03-18)


### ⚠ BREAKING CHANGES

* rename Z-prefixed generated names to ZeroAlloc-prefixed

### Features

* add ZeroAlloc.Validation.Inject source generator with AddZeroAllocValidators() ([778788e](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/778788ec93e3c7627f524978df106591491d6ec8))
* add ZeroAlloc.Validation.Inject, ZeroAlloc.Validation.Options, and AspNetCore rename ([c148dba](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/c148dba577b137688fbe59d65d3a698f8432c5a5))
* add ZeroAlloc.Validation.Options integration tests ([b80caed](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/b80caed7c22b30c3936de0b11bde0b22d0874a11))
* add ZeroAlloc.Validation.Options runtime project with ZeroAllocOptionsValidator&lt;T&gt; ([ed2cdca](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/ed2cdca1b5c480bcbbaba5e6fadd4b23b23f5c78))
* add ZeroAlloc.Validation.Options.Generator emitting ValidateWithZeroAlloc() overloads ([4f32ef7](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/4f32ef76fb1598bdcd2e2b27030264c7c07bdda9))
* rename Z-prefixed generated names to ZeroAlloc-prefixed ([026a720](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/026a7203e8f5b0639ec647f4d023fc73aee0e42a))
* wire ValidatorRegistrationEmitter into AspNetCore generator, resolve via ValidatorFor&lt;T&gt; ([09716fa](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/09716faf8b887823f5da1a720f9ad637137b4c12))


### Bug Fixes

* add PrivateAssets=all on Inject reference in AspNetCore.Generator ([73b83fd](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/73b83fd4e6fa729efb9d583e6371c1da7d40a656))
* emit services local in ValidateWithZeroAlloc body, add empty-input test ([39ac5eb](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/39ac5ebf7dc9d86eaa37414b2f183536ad7d4d38))
* rename test method to match ZeroAlloc-prefixed convention ([a9b4589](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/a9b458965ec637a39f648c55e0ee066ad5d4d0e6))
* skip null options in ZeroAllocOptionsValidator instead of passing to validator ([3642b96](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/3642b96ebd7c5f8a79d2770b3dc3b3683de5f23a))


### Documentation

* add Inject and Options design doc ([80f6642](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/80f66420535d84df7ac17d8494c96f94d6f1172a))
* add Inject and Options implementation plan ([c632c1f](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/c632c1f7d5980f3e98caf8fe196cd0562b976079))
* rename AddZeroAllocValidation to AddZeroAllocAspNetCoreValidation in design doc ([2f62333](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/2f62333e9d7f78b3438f1f08926b9b4cf9a72f59))
* update aspnetcore.md, add inject.md and options.md, update README with new packages ([1538f74](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/1538f745d5e3b1ff9988d898418507374d6ffccc))


### Tests

* add Inject integration tests and cross-package idempotency test ([006529d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/006529d4ab81bdf0acaf9d84047da638bc53a9c2))

## [0.1.2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v0.1.1...v0.1.2) (2026-03-17)


### Bug Fixes

* correct Build badge URL in README ([#3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/issues/3)) ([bae459a](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/bae459a72fbc137b8bc5b5ce1398a043e5b0c9dc))

## [0.1.1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/compare/v0.1.0...v0.1.1) (2026-03-17)


### Features

* add [CustomValidation] for cross-property multi-failure custom logic (ZV0013) ([7ebfbd5](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/7ebfbd55df538206fc72dfca2d0cb27ac115f973))
* add [DisplayName] attribute for display-name override in error messages ([bbfc0a4](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/bbfc0a43281994ceaac5b541194e76e59bef91c7))
* add [EmailAddress] and [Matches] validation attributes ([e1e4bab](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/e1e4babf5806f12b6d3799e94ec400e0da4466fe))
* add [Equal] and [NotEqual] validation attributes ([574ab2a](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/574ab2a0e609217279f6b2629777f9048e3b68aa))
* add [ExclusiveBetween] validation attribute ([cbdba7f](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/cbdba7fca321b42cf5d516aac9bf03495e4c88d3))
* add [GreaterThan], [LessThan], [InclusiveBetween] validation attributes ([779da6c](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/779da6c98a97d6a6d88568e8e27d1cadb5c6ebc0))
* add [GreaterThanOrEqualTo] and [LessThanOrEqualTo] validation attributes ([c7ec8c8](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/c7ec8c855b1fb3ebcc95311344ae1ae464f5e18b))
* add [IsEnumName] validation attribute ([bbad892](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/bbad892ebc28924b5b6f9f6c70070ef4d7e12d47))
* add [IsInEnum] validation attribute with prop-type forwarding in BuildCondition ([fcdca32](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/fcdca327d9ee7999d1962b02fe3e7464a30038f4))
* add [Length] validation attribute ([49bfc38](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/49bfc3865dc495ef9e26ecc7a404a1772f73bb09))
* add [MinLength] and [MaxLength] validation attributes ([7755001](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/77550011aa044e03c45995c6b1e914462e2260a8))
* add [Must] validation attribute with instance method predicate ([d46bff5](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/d46bff5c79ad4260ce9872c452e32956878100c4))
* add [NotNull] and [NotEmpty] validation attributes ([8adcfe6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/8adcfe69200b340bf5b26ac73e5a6448871b065f))
* add [Null] and [Empty] validation attributes ([c4288a0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/c4288a051ef18b6a28b0aba06f63c8931ae18c13))
* add [PrecisionScale] validation attribute and DecimalValidator helper ([e07437c](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/e07437c469309fce30b39868f370f6dc2544a17a))
* add [SkipWhen] class-level skip guard for conditional validation bypass ([6bd981a](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/6bd981ada0fcf3e0ad2b949e4d3cf51262df5ba5))
* add [StopOnFirstFailure] attribute; default to continue mode for property rules ([bdd7db5](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/bdd7db54c4cd7bd32ad9517ab768503ed19fe182))
* add [Validate(StopOnFirstFailure = true)] for validator-level fail-fast cascade ([cdcb5ef](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/cdcb5ef879c9eded6a5d29feb5e059e37255d291))
* add [ValidateWith] attribute for explicit nested validator override ([6c3e8f1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/6c3e8f168541b8e54332651210e770b2b324008d))
* add {PropertyValue} runtime placeholder to custom messages ([f12ec6e](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/f12ec6efeb0e97892a381554d5aa4f2c192784c6))
* add ASP.NET Core auto-validation integration tests ([e4368fe](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/e4368fed0ea28176db0dae8cd1af876ded77d559))
* add BehaviorDiscoverer to classify sync and async pipeline behaviors ([f388099](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/f38809937fc39ea65efefa87dea5ca73b5625ca1))
* add benchmark project scaffold ([d9f11ef](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/d9f11ef0c71474cba3911b4e24e978f9ba4a2b48))
* add collection [Validate] element detection helpers to RuleEmitter ([ff5387c](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/ff5387c2088c14b3c8d9dd0d8077970b97362bd5))
* add CollectionModelBenchmark and complete benchmark suite ([f7a3879](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/f7a38790a694914e032e74ee136ecffa487ae034))
* add ErrorCode and Severity named params to validation attributes ([51bcc2a](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/51bcc2a958b490472fc60ad6a7ca45c870ec4d8e))
* add FlatModelBenchmark (ZeroAlloc vs FluentValidation) ([c39a527](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/c39a527cdadbf25352547116906df802fed559b9))
* add gen-time message placeholder substitution ({PropertyName}, {ComparisonValue}, etc.) ([216e547](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/216e5477bad4d3d36a75c2f66d5717f16e019d37))
* add nested [Validate] detection helpers to RuleEmitter ([7d27392](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/7d27392a9550b75a06ac775e6a3d4f9aab513745))
* add NestedModelBenchmark (ZeroAlloc vs FluentValidation) ([a500659](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/a50065946c49426099ddc76459cf97a6bf8770ad))
* add ValidateAsync virtual method to ValidatorFor&lt;T&gt; ([5eea447](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/5eea447af7bc1fb113578b5f680476d6c68484ca))
* add ValidationAttribute base and [Validate] marker ([756794d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/756794d0ad0c5b1bc9ba2f0768ab61ce9d59cfc3))
* add When/Unless conditional named params to ValidationAttribute ([0d1ea3e](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/0d1ea3e086088a4fd665a9b73b4c7a0698373866))
* add ZeroAlloc.Pipeline package references ([0118498](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/011849872d524d0e3158134178085ed7b95b2ff2))
* add ZV0011/ZV0012 diagnostics for [ValidateWith] attribute validation ([797a05e](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/797a05ec5cdbf992e26d1eb2aa831db4ec89c108))
* add ZV0015 diagnostic for duplicate pipeline behavior Order values ([d46c4ed](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/d46c4eda32dec0b13ecb3d03a969c6e098733cc5))
* add ZValidation.AspNetCore.Generator emitting action filter and DI extension method ([4fc908a](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/4fc908aa2d7f0822d965217cb474c40c8471cfbd))
* emit async ValidateAsync override when async behaviors present ([ff28710](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/ff28710ab2a791640eb9853f750489b86ac29e64))
* emit collection validation loops with bracket-indexed property names ([754e1ad](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/754e1ad625312348b1e82bd5cbfc856476e384a3))
* emit sync pipeline behavior chain in generated Validate() ([425488d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/425488d339e58d3dce5ab9d5b700190077126f29))
* forward ZeroAlloc.Inject lifetime attributes from model to generated validator ([b63cf9f](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/b63cf9f1be7daa07832e095dcbe40bda0ea759fd))
* generator discovers [Validate] classes via incremental pipeline ([cce0e84](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/cce0e8400a7c63d6f28806962b17a72c1b7dcb26))
* generator emits validator class shell with correct namespace and base type ([f11ef74](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/f11ef748e382e28468b4afb5f149d799f0189e89))
* generator emits zero-alloc Validate() body with stackalloc buffer ([36cfdbf](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/36cfdbf658af0c40a92a8dc69f8fdd7deec42305))
* scaffold ZValidation core types ([bd1bfc0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/bd1bfc0d707c513482af09b3a99733bfb4a9f797))
* scaffold ZValidation.AspNetCore project ([2bdbbdd](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/2bdbbddd1523efc80a5090154af0b8a0f5ed2160))
* scaffold ZValidation.Generator (Roslyn incremental generator) ([e1ac063](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/e1ac063e7404f4489d2085c31b91fe053641d25f))
* scaffold ZValidation.Testing with framework-agnostic assertions ([6a4f71f](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/6a4f71f71ef282943ace42c8a7406dd62e752d50))
* switch to List&lt;ValidationFailure&gt; for models with nested [Validate] properties ([31e9675](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/31e96759b34a20895bdc4e61011c2badacc2d3bd))
* update ZValidationActionFilter to IAsyncActionFilter using ValidateAsync ([0cd2bab](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/0cd2babad93dbfe3bacd0d7c1a3c8d512c36a45f))
* use constructor injection for nested validator fields ([01080c9](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/01080c9373f545cbb3db63a646e3708a3a1ea476))
* wire BehaviorDiscoverer into incremental generator pipeline ([2a76a84](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/2a76a848589278fbce8af9a7aebed4d12faa6e42))
* wire ZValidation.AspNetCore.Generator as analyzer into ZValidation.AspNetCore ([9757efc](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/9757efce64fc46913c757d0ff0917317ee597da5))


### Bug Fixes

* address code review issues in benchmark suite ([e949f5f](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/e949f5f878da048263ac4f4c829d67bff2866cd5))
* advanced.md - resolve IsDraft naming conflict in SkipWhen example ([9cea361](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/9cea361f3c469478d9f0dfce9dcb1da3765a3086))
* align AddSource hint names with ZeroAlloc.Validation branding ([5a7098a](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/5a7098a50522d7544bb7165083551450a973d61f))
* correct nested-validation doc accuracy issues ([62637d6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/62637d61f91f919ac3c8c69a582a818e4f4d6ec7))
* correct test name and improve assertion clarity in NestedValidationTests ([1bcd961](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/1bcd96153a64df6688935f1b802569b3a3df00f9))
* document Severity enum invariant; rename sb2; add escape test for ErrorCode ([d80866d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/d80866d11c290861d71fdbc7b5578b182c840d5b))
* error-messages ErrorCode example - stack attributes on single property ([e8f57d8](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/e8f57d849f2b33f29062a6a28158105b9f0a46f7))
* improve nested-validation doc quality ([4c44120](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/4c4412035f3e39545f16e26876740a31543712bf))
* propagate ErrorCode and Severity through nested/collection validators ([d9fd77e](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/d9fd77ee88f3abf7088cae8c9dcb7eb07d8e8d9e))
* remove redundant OutputItemType=Analyzer from generator test reference ([8a39803](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/8a39803fc9bc0acbfb07a110dadf48c52545567c))
* revert generated API surface names to spec-required ZValidation* identifiers ([efda10d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/efda10d1d7257de67db0d443f6c7af2349f3efab))
* revert Single back to First (HLQ005 forbids Single) ([dd649df](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/dd649df86a9c79e42a20459e5e248e7b52e33c22))
* use fully qualified validator name for cross-namespace nested types ([0d50c3a](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/0d50c3ad310ab2a6a3b6569f5a4bf8dd016350ed))
* use index-based variable names in collection loop to prevent collision ([c86f8a6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/c86f8a6f548a2f9209036753a0eeeff532f3d435))
* use Single instead of First in nested metadata propagation tests ([45d46b1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/45d46b1e9f83b01703c4086d31cc4ed6d5332a5f))
* wrap nested-path return sites in ValidateAsync, fix BehaviorCache equality and Analyzer paths ([dfa4e69](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/dfa4e697e7ec68cfcecb488b705fc9a1b69e5e69))


### Performance

* lazy-allocate flat-path buffer — zero alloc on valid path ([4c0151b](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/4c0151b70257093142e29b47310cec0fc375064d))
* replace List&lt;ValidationFailure&gt; with ArrayPool-backed FailureBuffer in mixed path ([6c29aad](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/6c29aad57725cced9bc014905bf0dc1b5eaf82f4))


### Refactoring

* add clarifying comment to EmitNestedPathStop property group handling ([3083c29](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/3083c2929c01ef403a099f33c4d7438108e77114))
* cache DiscoverAll in incremental provider and fix WrapReturnSites comment ([c78efe8](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/c78efe8e04dc77a221327f3016460db8ab940d5f))
* remove AppDomain hook and hardcoded NuGet paths from generator setup ([f5dc08b](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/f5dc08be4a7b98335c432fdf9f751c5d70a3a7a5))
* rename directories and files for ZeroAlloc.Validation rebrand ([0f2fae2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/0f2fae2cfa4afe0fdb594ad93af127f89140eaa8))
* rename namespaces and update generator FQNs to ZeroAlloc.Validation ([d1ddc44](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/d1ddc441e26d4416f38bf509abf6e989df4fda77))
* rename test to accurately describe null guard emission check ([701179a](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/701179aa4767605b69e0e51b2a6af495acd3bebf))
* update solution and project file references ([fee38ca](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/fee38cae0bf0224841c45678bdcf6db652408920))
* update test namespaces and using statements ([bfa6e6c](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/bfa6e6c5626610eb87021e43c6352eb9acd18225))
* use internal visibility on EmitValidateBodyAsString ([ba22c7d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/ba22c7dddea30783fd69b5524832bca378997cc2))


### Documentation

* add {PropertyValue} placeholder design doc ([f089207](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/f089207cc7ff5ba77fbf144c12c3fc2d87d164eb))
* add {PropertyValue} placeholder implementation plan ([395f867](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/395f867caa9be48d80f1155f0d59c8315ee70aab))
* add advanced features page ([41b169e](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/41b169eb24910655bcd672313c34932eafbad134))
* add ASP.NET Core + DI lifetime forwarding implementation plan ([cf00938](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/cf00938e389347ac82ba421ca22581b6205d2177))
* add aspnetcore integration page ([a17b963](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/a17b963732e232aea7b509cf340f26a2af1feda9))
* add attribute API and generator implementation plan ([9142d8c](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/9142d8c03187440ceff72fb7f872cc7e3878a620))
* add attribute API and source generator design ([23cb159](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/23cb159b6d85a24dc345f563cd2b27e30c46a1f5))
* add attribute reference page ([d9b4c72](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/d9b4c7278fdbc6df1d866a9d98851b1cf6a98d1d))
* add benchmark implementation plan ([da2efca](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/da2efca816bcdedf31efc574bb326569b55436fc))
* add benchmark project design doc ([a57e9b1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/a57e9b1f4c8155ced3a1c4d32ae371cec1c25ea5))
* add benchmarks README with environment info and results ([1adac78](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/1adac784db6291391e0a8a2757567eb5a1adc1b0))
* add collection validation design ([c262041](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/c262041a4d4015432da43744b2dcc0599d0b5635))
* add collection validation implementation plan ([a0c7bdc](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/a0c7bdce646d36d6f8b625593cd9ee5552af3593))
* add collection-validation page ([ec3048e](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/ec3048eeb1c1ce4638e3f9dc65702a4471e430dd))
* add complex property validation design ([b7ab237](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/b7ab237652dc9622090f46bc2b0b949967aa955f))
* add custom-validation page ([20452b1](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/20452b1f2d6c913d08523aee50975b879be78191))
* add design doc for ASP.NET Core integration and DI lifetime forwarding ([a1b2d6b](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/a1b2d6bb02b2408c4a96884c1b6cd3b20550916a))
* add design doc for enriched failure metadata and cascade stop ([4105a69](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/4105a691d3d999d524413ece30a2de0fbd32b5f8))
* add design doc for missing built-in validators ([32741c6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/32741c693546d55195c4112c784999ae6a730050))
* add design doc for nested object and collection validation ([ee8bcb5](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/ee8bcb54d7e3ad7e99183bc20d36fb6590496a55))
* add design doc for placeholders, [Must], and [When]/[Unless] ([0821487](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/0821487bbdcf9a8fd1aa76bed42370c679933b43))
* add display name override + validator-level cascade design doc ([5ee69c2](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/5ee69c21d2bbd73e562ac9f3609337e6755f4a15))
* add documentation design doc (README + Docusaurus) ([b4ea7e6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/b4ea7e6636daefc45d3ccb716429fb2ac04eaf99))
* add documentation implementation plan ([38432c7](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/38432c75817fe1524dbd73d1c00f20ad857b9d78))
* add error-messages page ([9ee5365](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/9ee536517197499b3c68580180dc5e7c59d51ed5))
* add getting-started page ([7a778a0](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/7a778a0392b1c055ba09fa1dd2dad6cdac2be31a))
* add implementation plan for enriched metadata and cascade stop ([ce085d3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/ce085d305bc77743db9d60fe6264dee2b88bcc84))
* add implementation plan for missing built-in validators ([ec66dd6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/ec66dd628ec7096669e17e5378e3534f215dd5ce))
* add implementation plan for nested/collection validation ([82de834](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/82de834da7033453f9275fd74f3301ee360f3936))
* add implementation plan for placeholders, [Must], and [When]/[Unless] ([1860866](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/18608668ff070f12e075103c432cfb5478009d36))
* add nested-validation page ([eabe195](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/eabe195f9fd4546334a380793181ef6b1ec4d2d0))
* add org-wide documentation uniformization design ([3cbc7ff](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/3cbc7ff47bae148cdb352979be096c7b39db31d1))
* add org-wide documentation uniformization implementation plan ([b806693](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/b806693d3d9d7921d7438c8153c690784a4e6873))
* add performance page ([6dbd0cd](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/6dbd0cd5893cc44ac80b5887e6c45c21f9a91517))
* add pipeline behaviors design doc ([bbd2b7f](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/bbd2b7fbb16eacd2d0c83e34ec60cf3b8d1a634f))
* add pipeline behaviors implementation plan ([2db285b](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/2db285bef145335bcb2a8e5bf4b8d9c7842ff129))
* add root README with pitch, examples, and performance table ([4fad9e5](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/4fad9e55bd571c11ab505897fcc297f1bb3d8106))
* add test gap closure implementation plan ([630a95f](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/630a95fe087c7bae528285a6825c9bd60c3533f9))
* add testing page ([8d4f768](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/8d4f7683ceaff00262d634e116bc2fcb0d76f333))
* add v1 features design for §4.3 CustomValidation, §15 SkipWhen, §20 FailureBuffer ([c861e58](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/c861e58d65bee5d993c6117c2f95ea56fc90ed21))
* add ZV0015 diagnostic to diagnostics reference ([b3f3d80](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/b3f3d80aa26b5523ee658b19f8a2fe388a4df55e))
* document buffer over-allocation intent in EmitFlatPath ([2cbcbab](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/2cbcbabcb57b300933c9a62bd64ec4d3105069c3))
* document clearArray: false safety and Grow() trigger condition in FailureBuffer ([443fc1c](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/443fc1c39f21e4b4362397d7582140b0cc468210))
* document omitted null-guard test in ValidateWithTests ([ca1b84f](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/ca1b84ff6002fc29b76414df43aa6bac390a7b58))
* fix attribute reference accuracy (messages, signatures, examples) ([6c95822](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/6c958223cce646a8518bdb7ed199141fc195b201))
* fix benchmarks README — remove non-existent attribute, fix FV baseline ratios ([623a848](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/623a8488a81adda0a0325fd72c418163f19b994b))
* fix generated class description in getting-started ([49ebc03](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/49ebc0349d176e1da6c7421e178ff7aecfd092d2))
* fix README quick-start example and documentation links ([4c9f00f](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/4c9f00f874a020f0cba371d99bad9c92fb801ecf))
* mark §4.3 CustomValidation, §15 SkipWhen, §20 FailureBuffer as done ([de4969f](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/de4969f8367f045c9d043eeb99d3a7d73bbfdfd7))
* mark §5.5 DisplayName and §7.2 validator-level cascade as done in features.md ([22d2126](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/22d2126f01865c9c8123fc3df011ae915d79098c))
* mark complex property and collection validation as complete in features.md ([0357949](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/0357949014bb11777e5c1b0a0daf27c939c41816))
* mark ErrorCode, Severity, and cascade stop as complete in features.md ([22f417d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/22f417d982221920bb5654df0d759f25ef196e31))
* rewrite features.md with attribute-based API and accurate implementation status ([db88a9d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/db88a9d8a57c012b41e899e7f1b439a1bb743743))
* **test:** document StopOnFirstFailure + CustomValidation interaction ([f3dadfe](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/f3dadfe696f52079765e222d2083fe5765cdfb41))
* update all documentation for ZeroAlloc.Validation rebrand ([41e147a](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/41e147a5963572614672ac3753492928d20a2f1d))
* update features.md with implementation status ([05590b9](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/05590b9ad24e3f7fb0464faec3312ff0b3525060))


### Tests

* add [ValidateWith] integration tests ([49d6cc3](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/49d6cc33447c789fe1a1268d986956eafd699f5d))
* add {PropertyValue} placeholder integration tests; mark feature complete ([8269abc](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/8269abc8c08a59030012b8bcf2430b6fda7c4159))
* add end-to-end integration tests for all new validators ([0d0b720](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/0d0b720a32dda9bc3d5fa59ef53f7add7b8ebc6c))
* add end-to-end integration tests for attribute-based validation ([d5fa4d5](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/d5fa4d54d23fb132ed77468d4bd7db84eb8e1277))
* add end-to-end integration tests for collection property validation ([f62f7ad](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/f62f7adb13a9428374f41d0e3cbb11208bd78492))
* add end-to-end integration tests for nested property validation ([ba3cad6](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/ba3cad6bc22a2acfd1475dca09d3e787bacd4891))
* add failing generator tests for {PropertyValue} placeholder ([3d8cafe](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/3d8cafe9a61a1f3b73f6567be7ed9fb6e1d56798))
* add generator tests for collection validation bracket notation and null guard ([2058939](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/205893927aa749afa33ed401097a8c33d5e07d26))
* add generator tests for nested validation dot-prefix and null guard ([0df1d7d](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/0df1d7dcef35e0eb7d1522e51656097208771e6c))
* add Matches integration tests and missing generator emission tests ([fb65b9b](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/fb65b9ba9643a77a61801fa2489bb0405a9a41d4))
* add Message coverage for all validation attributes ([8b7daeb](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/8b7daeb9b4a16e4c59f39121c10e6c3e2314c9ac))
* add missing attribute declaration and generator tests for [Equal] and [NotEqual] ([eec22b5](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/eec22b5bdac874f12f9c61ca7bb8284a9e8ede13))
* add MSTest compat test project ([4c753dd](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/4c753dd173b4e9fd0c55791607a2250e130275ed))
* add MustAttribute_UnlessDefaultsToNull symmetry test ([7e7a621](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/7e7a621340ba4562267e485a686d5c9c65562f28))
* add NUnit compat test project ([a7ecfcc](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/a7ecfcccc0d031a0634afaf6c4bea6eec60ec439))
* add standalone MinLength/MaxLength placeholder tests and clarify operator precedence ([f3c1544](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/f3c154499291ff2ffe87d43af040b3e25506a7b3))
* add xUnit test project with ValidationResult smoke tests ([7799c14](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/7799c14c4814d4009bab8aff623a2edac44b64a0))
* add ZV0013 diagnostic test for invalid [CustomValidation] method signature ([215215b](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/215215b4931aae1d802c9f4047346cf339cc2593))
* close remaining test gaps (sparse collections, enum name case, cascade+when) ([ba126c9](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/ba126c9dff61391ce8ef1c55935a108232a8e776))
* close test gaps (InclusiveBetween placeholder, Must+When); update features.md ([6640bb4](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/6640bb4bf3f73db1dd824f9fe85d71c19e148d47))
* fill gaps in nested validation coverage ([d2d28ae](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/d2d28ae82268992b2c63111810bff223ca717902))
* improve HasErrorWithMessage diagnostics and add Must default message test ([526895f](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/526895f4d7ca34a21ec85373a720cfa26dc160a3))
* verify ForModel returns behaviors sorted by Order ([6127d68](https://github.com/ZeroAlloc-Net/ZeroAlloc.Validation/commit/6127d681eb0e97370eee4b35f808ab963ad2f35d))
