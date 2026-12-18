# Changelog

All notable changes to the Nucleo packages are documented here. The packages are versioned together and
follow [Semantic Versioning](https://semver.org).

## [Unreleased]

## [2.0.0] - 2026-12-18

### Added

- **Nucleo.Mediator**
  - Notifications: `INotification`, `INotificationHandler<T>`, `IPublisher.PublishAsync`, with sequential
    (default) and parallel publishers and support for custom `INotificationPublisher`s.
  - `IRequest` and `IRequestHandler<TRequest>` for requests that return nothing, without `Unit`.
  - `ISender` and `IPublisher`, both implemented by `IMediator`.
  - `AddNucleoMediator(Action<MediatorOptions>)`: assemblies, behaviors, handler lifetime, notification publisher.
  - Closed pipeline behaviors, which apply only to the requests they implement.
  - `RequestValidationException`, shared by all validation behaviors.
- **Nucleo.Mediator.Behaviors** (new package): `LoggingBehavior` and `DataAnnotationsValidationBehavior`.
- **Nucleo.Mediator.FluentValidation** (new package): `FluentValidationBehavior`.
- **Nucleo.Repository**
  - Specifications: `Specification<T>`, `Specification<T, TResult>` (projection), `ISpecification<T>` and
    `SpecificationEvaluator`.
  - `PagedResult<T>` and `GetPagedAsync`.
  - `ExistsAsync`, `ListAsync`, `AddAsync`, `AddRangeAsync`, `UpdateRange` and `DeleteWhereAsync`.
- **Nucleo.Repository.EntityFrameworkCore**: implementation of all of the above, `EfSpecificationEvaluator`,
  and `EfUnitOfWork.CreateRepository<T>()` to return custom repositories.
- Package icon, SourceLink, symbol packages, deterministic builds and package validation.

### Changed

- Breaking: new members on `IMediator`, `IReadRepository<T>` and `IRepository<T>`. Code that only consumes
  these interfaces needs no change; your own implementations of them must add the new members.
- Documentation, XML docs and error messages are now in English.
- Calling `AddNucleoMediator` twice with the same assembly no longer throws.

## [1.0.0] - 2026-12-18

- First release: `Nucleo.Mediator`, `Nucleo.Repository` and `Nucleo.Repository.EntityFrameworkCore`.

[2.0.0]: https://github.com/RafaelCss/libs/compare/v1.0.0...v2.0.0
[1.0.0]: https://github.com/RafaelCss/libs/releases/tag/v1.0.0
