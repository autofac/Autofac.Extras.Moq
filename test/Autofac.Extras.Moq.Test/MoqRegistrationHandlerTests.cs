// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Autofac.Core;
using Autofac.Core.Resolving.Pipeline;
using Autofac.Extras.Moq.Test.Stubs;
using Autofac.Features.Metadata;
using Autofac.Features.OwnedInstances;

namespace Autofac.Extras.Moq.Test;

public class MoqRegistrationHandlerTests
{
    private readonly MoqRegistrationHandler _systemUnderTest;

    public MoqRegistrationHandlerTests()
    {
        _systemUnderTest = new MoqRegistrationHandler(new HashSet<Type>(), new HashSet<Type>());
    }

    [Fact]
    public void RegistrationsFor_AbstractClass()
    {
        var registrations = GetRegistrations<TestAbstractClass>();

        Assert.NotEmpty(registrations);
    }

    [Fact]
    public void RegistrationsFor_AlreadyRegistered()
    {
        var registrations = GetRegistrations<TestImplementationOneA>(s => new[]
        {
            new ServiceRegistration(new Mock<IResolvePipeline>().Object, new Mock<IComponentRegistration>().Object),
        });

        Assert.Empty(registrations);
    }

    [Fact]
    public void RegistrationsFor_ArrayType()
    {
        var registrations = GetRegistrations<ITestInterfaceOne[]>();

        Assert.NotEmpty(registrations);
    }

    [Fact]
    public void RegistrationsFor_ConcreteClass()
    {
        var registrations = GetRegistrations<TestImplementationOneA>();

        Assert.NotEmpty(registrations);
    }

    [Fact]
    public void RegistrationsFor_CreatedServiceType()
    {
        var createdServiceTypes = new HashSet<Type> { typeof(TestImplementationOneA) };
        var handler = new MoqRegistrationHandler(createdServiceTypes, new HashSet<Type>());
        var registrations = handler.RegistrationsFor(new TypedService(typeof(TestImplementationOneA)), s => Enumerable.Empty<ServiceRegistration>());

        Assert.NotEmpty(registrations);

        createdServiceTypes.Add(typeof(TestImplementationOneB));
        registrations = handler.RegistrationsFor(new TypedService(typeof(TestImplementationOneB)), s => Enumerable.Empty<ServiceRegistration>());

        Assert.NotEmpty(registrations);
    }

    [Fact]
    public void RegistrationsFor_GenericType()
    {
        var registrations = GetRegistrations<ITestGenericInterface<TestImplementationOneA>>();

        Assert.NotEmpty(registrations);
    }

    [Fact]
    public void RegistrationsFor_IEnumerable()
    {
        var registrations = GetRegistrations<IEnumerable<ITestInterfaceOne>>();

        Assert.Empty(registrations);
    }

    [Fact]
    public void RegistrationsFor_IStartableType()
    {
        var registrations = GetRegistrations<ITestStartable>();

        Assert.Empty(registrations);
    }

    [Fact]
    public void RegistrationsFor_Interface()
    {
        var registrations = GetRegistrations<ITestInterfaceOne>();

        Assert.NotEmpty(registrations);
    }

    [Fact]
    public void RegistrationsFor_Lazy()
    {
        var registrations = GetRegistrations<Lazy<ITestInterfaceOne>>();

        Assert.Empty(registrations);
    }

    [Fact]
    public void RegistrationsFor_Meta()
    {
        var registrations = GetRegistrations<Meta<ITestInterfaceOne>>();

        Assert.Empty(registrations);
    }

    [Fact]
    public void RegistrationsFor_NonClass()
    {
        var registrations = GetRegistrations<int>();

        Assert.Empty(registrations);
    }

    [Fact]
    public void RegistrationsFor_NonTypedService()
    {
        var registrations = _systemUnderTest.RegistrationsFor(
            new KeyedService("key", typeof(string)),
            null);

        Assert.Empty(registrations);
    }

    [Fact]
    public void RegistrationsFor_Owned()
    {
        var registrations = GetRegistrations<Owned<ITestInterfaceOne>>();

        Assert.Empty(registrations);
    }

    [Fact]
    public void RegistrationsFor_SealedConcreteClass()
    {
        var registrations = GetRegistrations<TestSealedClass>();

        Assert.NotEmpty(registrations);
    }

    [Fact]
    public void RegistrationsFor_String()
    {
        var registrations = GetRegistrations<string>();

        Assert.Empty(registrations);
    }

    private IEnumerable<IComponentRegistration> GetRegistrations<T>(Func<Service, IEnumerable<ServiceRegistration>>? regAccessor = null)
    {
        regAccessor ??= s => Enumerable.Empty<ServiceRegistration>();

        return _systemUnderTest.RegistrationsFor(new TypedService(typeof(T)), regAccessor);
    }
}
