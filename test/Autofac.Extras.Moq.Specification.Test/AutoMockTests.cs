// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

using Autofac.Core;
using Autofac.Extras.Moq.Specification.Test.Stubs;

namespace Autofac.Extras.Moq.Specification.Test;

public class AutoMockTests
{
    [Fact]
    public void AbstractDependencyIsFulfilledWithMock()
    {
        using (var mock = AutoMock.GetLoose())
        {
            var component = mock.Create<TestConsumesAbstractClass>();
            Assert.Equal(
                mock.Mock<TestAbstractClass>().Object,
                component.InstanceOfAbstractClass);
        }
    }

    [Fact]
    public void BuildCallbackRegistrationOverridesAutoMock()
    {
        var service = new TestImplementationOneA();
        using (var mock = AutoMock.GetLoose(b => b.RegisterInstance(service).As<ITestInterfaceOne>()))
        {
            var resolved = mock.Create<ITestInterfaceOne>();
            Assert.Same(service, resolved);
        }
    }

    [Fact]
    public void CreateWithConcreteDependencyWithoutDefaultConstructorDoesNotThrow()
    {
        // Issue #15
        // Dependency chains that have concrete types without default constructors
        // end up failing to be mocked because the DynamicProxy wants a zero-param ctor.
        using (var env = AutoMock.GetLoose())
        {
            // Shouldn't throw on resolve.
            var exception = Record.Exception(() => env.Create<ConsumesConcreteTypeWithoutDefaultConstructor>());
            Assert.Null(exception);
        }
    }

    [Fact]
    public void GetLooseDoesNotThrowOnUnmetExpectation()
    {
        using (var mock = AutoMock.GetLoose())
        {
            var exception = Record.Exception(() => RunWithSingleExpectationTest(mock));
            Assert.Null(exception);
        }
    }

    [Fact]
    public void GetLooseDoesNotThrowWhenAllExpectationsAreSetUp()
    {
        using (var mock = AutoMock.GetLoose())
        {
            var exception = Record.Exception(() => RunTest(mock));
            Assert.Null(exception);
        }
    }

    [Fact]
    public void StrictDisposableDependencyWithSetupDoesNotThrow()
    {
        using (var mock = AutoMock.GetStrict())
        {
            // Should not throw on dispose of AutoMock.
            mock.Mock<ITestDisposable>().Setup(x => x.Dispose());
            var exception = Record.Exception(() => mock.Create<ConsumesDisposable>());
            Assert.Null(exception);
        }
    }

    [Fact]
    public void StrictDisposableDependencyWithoutSetupDoesNotThrowOnDispose()
    {
        using (var mock = AutoMock.GetStrict())
        {
            // No setup for strict mock on IDisposable
            // Should not throw on dispose of AutoMock.
            var exception = Record.Exception(() => mock.Create<ConsumesDisposable>());
            Assert.Null(exception);
        }
    }

    [Fact]
    public void StrictDisposableDisposedBySystemUnderTestWithoutSetupThrows()
    {
        using (var mock = AutoMock.GetStrict())
        {
            var sut = mock.Create<DisposesDisposable>();

            Assert.Throws<MockException>(() => sut.DisposeDependency());
        }
    }

    [Fact]
    public void StrictDisposableDisposedBySystemUnderTestWithSetupDoesNotThrow()
    {
        using (var mock = AutoMock.GetStrict())
        {
            mock.Mock<ITestDisposable>().Setup(x => x.Dispose());
            var sut = mock.Create<DisposesDisposable>();

            // No throw
            var exception = Record.Exception(() => sut.DisposeDependency());
            Assert.Null(exception);
        }
    }

    [Fact]
    public void StrictManuallyRegisteredDisposableMockDoesNotThrowOnDispose()
    {
        var mock = new Mock<IDisposable>(MockBehavior.Strict);
        var exception = Record.Exception(() =>
        {
            using (var autoMock = AutoMock.GetStrict(cfg => cfg.RegisterMock(mock)))
            {
                autoMock.Create<ConsumesDisposable>();

                // no throw.
            }
        });
        Assert.Null(exception);
    }

    [Fact]
    public void ConcreteDisposableDependenciesAreDisposedWithContainer()
    {
        RequiresAConcreteDisposableType sut;
        using (var mock = AutoMock.GetStrict())
        {
            sut = mock.Create<RequiresAConcreteDisposableType>();

            Assert.False(sut.DependencyDisposed);
        }

        Assert.True(sut.DependencyDisposed);
    }

    [Fact]
    public void GetFromRepositoryUsesLooseBehaviorSetOnRepository()
    {
        using (var mock = AutoMock.GetFromRepository(new MockRepository(MockBehavior.Loose)))
        {
            var exception = Record.Exception(() => RunWithSingleExpectationTest(mock));
            Assert.Null(exception);
        }
    }

    [Fact]
    public void GetFromRepositoryUsesStrictBehaviorSetOnRepository()
    {
        using (var mock = AutoMock.GetFromRepository(new MockRepository(MockBehavior.Strict)))
        {
            Assert.Throws<MockException>(() => RunWithSingleExpectationTest(mock));
        }
    }

    [Fact]
    public void GetLooseWithUnmetExpectationsDoesNotThrow()
    {
        using (var loose = AutoMock.GetLoose())
        {
            var exception = Record.Exception(() => RunWithSingleExpectationTest(loose));
            Assert.Null(exception);
        }
    }

    [Fact]
    public void NonVerifiableExpectationsAreNotVerifiedOnDispose()
    {
        var exception = Record.Exception(() =>
        {
            using (var mock = AutoMock.GetLoose())
            {
                SetUpExpectations(mock);
            }
        });
        Assert.Null(exception);
    }

    [Fact]
    public void MockRepositoryIsAvailableOnLooseAndStrict()
    {
        Assert.NotNull(AutoMock.GetLoose().MockRepository);
        Assert.NotNull(AutoMock.GetStrict().MockRepository);
    }

    [Fact]
    public void RegisteredImplementationIsUsedInsteadOfMock()
    {
        var newServiceA = new TestImplementationOneA();

        using (var mock = AutoMock.GetLoose(cfg => cfg.RegisterInstance(newServiceA).As<ITestInterfaceOne>()))
        {
            var serviceA = mock.Create<ITestInterfaceOne>();
            Assert.NotNull(serviceA);
            Assert.Same(newServiceA, serviceA);
        }
    }

    [Fact]
    public void RegisteredMockInstanceIsUsedByCreatedComponent()
    {
        var mockA = new Mock<ITestInterfaceOne>();
        mockA.Setup(x => x.RunOne());
        using (var mock = AutoMock.GetLoose(cfg => cfg.RegisterMock(mockA)))
        {
            var component = mock.Create<TestConsumesMultipleInterfaces>();

            component.RunAll();
            mockA.VerifyAll();
        }
    }

    [Fact]
    public void RegisteredInstanceIsInvokedByCreatedComponent()
    {
        var serviceA = new TestImplementationOneA();
        using (var mock = AutoMock.GetLoose(cfg => cfg.RegisterInstance(serviceA).As<ITestInterfaceOne>()))
        {
            var component = mock.Create<TestConsumesMultipleInterfaces>();

            component.RunAll();

            Assert.True(serviceA.WasRun);
        }
    }

    [Fact]
    public void ConcreteClassDependencyIsFulfilledWithMock()
    {
        using (var mock = AutoMock.GetLoose())
        {
            var component = mock.Create<TestConsumesConcreteClass>();
            Assert.Equal(
                mock.Mock<TestImplementationOneA>().Object,
                component.InstanceOfClassA);
        }
    }

    [Fact]
    public void GetStrictWithAllExpectationsMetDoesNotThrow()
    {
        using (var strict = AutoMock.GetStrict())
        {
            var exception = Record.Exception(() => RunTest(strict));
            Assert.Null(exception);
        }
    }

    [Fact]
    public void GetStrictWithUnmetExpectationThrows()
    {
        using (var mock = AutoMock.GetStrict())
        {
            Assert.Throws<MockException>(() => RunWithSingleExpectationTest(mock));
        }
    }

    [Fact]
    public void UnmetVerifiableExpectationsThrowOnDispose()
    {
        Assert.Throws<MockException>(() =>
        {
            using (var mock = AutoMock.GetLoose())
            {
                SetUpVerifiableExpectations(mock);
            }
        });
    }

    [Fact]
    public void VerifyAllWithMetExpectationsDoesNotThrow()
    {
        using (var mock = AutoMock.GetLoose())
        {
            mock.VerifyAll = true;
            var exception = Record.Exception(() => RunTest(mock));
            Assert.Null(exception);
        }
    }

    [Fact]
    public void VerifyAllWithUnmetExpectationsThrowsOnDispose()
    {
        Assert.Throws<MockException>(() =>
        {
            using (var mock = AutoMock.GetLoose())
            {
                mock.VerifyAll = true;
                SetUpExpectations(mock);
            }
        });
    }

    [Fact]
    public void CreateUnregisteredGenericClassSucceeds()
    {
        var mock = AutoMock.GetLoose();
        Assert.NotNull(mock.Create<TestGenericClass<TestImplementationOneA>>());
    }

    [Fact]
    public void EnumerableDependencyContainsOnlyRegisteredTypesWhenAnyAreRegistered()
    {
        var autoMock = AutoMock.GetLoose(c =>
        {
            c.RegisterType<TestImplementationOneA>().As<ITestInterfaceOne>();
            c.RegisterType<TestImplementationOneB>().As<ITestInterfaceOne>();

            c.RegisterType<TestConsumesEnumerable>();
        });

        var wrapper = autoMock.Create<TestConsumesEnumerable>();

        Assert.Equal(2, wrapper.All.Count());
    }

    [Fact]
    public void EnumerableDependencyContainsMockWhenNoTypeIsRegistered()
    {
        var autoMock = AutoMock.GetLoose();

        var wrapper = autoMock.Create<TestConsumesEnumerable>();

        Assert.Single(wrapper.All);
    }

    [Fact]
    public void CreateWithParameterUsesMatchingConstructor()
    {
        using (var autoMock = AutoMock.GetStrict())
        {
            var obj = autoMock.Create<ClassWithParameters>(new NamedParameter("param1", 10));
            Assert.NotNull(obj);
            Assert.True(obj.InvokedSimpleConstructor);
        }
    }

    [Fact]
    public void MockOfDelegateTypeCanBeSetUpAndInvoked()
    {
        // Issue #48 - mocking a delegate type used to throw InvalidCastException
        // because the delegate Object does not implement IMocked<T>.
        using (var mock = AutoMock.GetLoose())
        {
            var delegateMock = mock.Mock<TestDelegate>();
            delegateMock.Setup(x => x(It.IsAny<int>())).Returns(20);

            Assert.Equal(20, delegateMock.Object.Invoke(5));
        }
    }

    [Fact]
    public void MockWithTypedParameterUsesConstructorWithArguments()
    {
        // Issue #42 - parameters passed to Mock<T> should be forwarded to the
        // constructor of the mocked type.
        using (var mock = AutoMock.GetLoose())
        {
            var abstractMock = mock.Mock<AbstractTypeWithParameter>(new TypedParameter(typeof(int), 8));
            abstractMock.Setup(q => q.DoThing()).Returns(16);

            Assert.Equal(8, abstractMock.Object.Param);
            Assert.Equal(16, abstractMock.Object.DoThing());
        }
    }

    [Fact]
    public void MockWithNamedParameterUsesConstructorWithArguments()
    {
        // Issue #42 - NamedParameter should map to the matching constructor parameter.
        using (var mock = AutoMock.GetLoose())
        {
            var abstractMock = mock.Mock<AbstractTypeWithParameter>(new NamedParameter("param", 42));

            Assert.Equal(42, abstractMock.Object.Param);
        }
    }

    [Fact]
    public void MockWithPositionalParameterUsesConstructorWithArguments()
    {
        // Issue #42 - PositionalParameter should map to the constructor parameter by index.
        using (var mock = AutoMock.GetLoose())
        {
            var abstractMock = mock.Mock<AbstractTypeWithParameter>(new PositionalParameter(0, 99));

            Assert.Equal(99, abstractMock.Object.Param);
        }
    }

    [Fact]
    public void MockWithParameterSelectsTheConstructorTheParametersSatisfy()
    {
        // Issue #42 - when the type has multiple constructors, the supplied
        // parameters should select the constructor they can fully satisfy. The
        // string parameter cannot satisfy the (int) constructor, so the (string)
        // constructor is chosen.
        using (var mock = AutoMock.GetLoose())
        {
            var abstractMock = mock.Mock<AbstractTypeWithMultipleConstructors>(new TypedParameter(typeof(string), "hello"));

            Assert.Equal("hello", abstractMock.Object.Text);
            Assert.Equal(0, abstractMock.Object.Number);
        }
    }

    [Fact]
    public void MockWithUnsatisfiableParameterFallsBackToParameterlessCreation()
    {
        // Issue #42 - when the supplied parameters don't satisfy any constructor
        // with arguments, mock creation falls back to the parameterless path. An
        // interface has no constructor to satisfy, so the parameter is ignored.
        using (var mock = AutoMock.GetLoose())
        {
            var interfaceMock = mock.Mock<ITestInterfaceOne>(new TypedParameter(typeof(int), 5));
            interfaceMock.Setup(x => x.DoWork()).Returns(7);

            Assert.Equal(7, interfaceMock.Object.DoWork());
        }
    }

    [Fact]
    public void MockOfClassWithDependenciesThrowsDependencyResolutionException()
    {
        using (var mock = AutoMock.GetLoose())
        {
            mock.Mock<ITestInterfaceOne>().Setup(s => s.DoWork()).Returns(7);
            Assert.Throws<DependencyResolutionException>(() => mock.Mock<TestConsumesInterface>());
        }
    }

    [Fact]
    public void CreateNonGenericReturnsSameInstanceAsCreateGeneric()
    {
        using (var mock = AutoMock.GetLoose())
        {
            var generic = mock.Create<TestImplementationOneA>();
            var nonGeneric = mock.Create(typeof(TestImplementationOneA));

            Assert.Same(generic, nonGeneric);
        }
    }

    [Fact]
    public void ChildScopeResolvesMockedService()
    {
        using (var mock = AutoMock.GetLoose())
        {
            mock.Mock<ITestInterfaceOne>().Setup(o => o.DoWork()).Returns(1);
            var rootScope = mock.Container;
            var childScope = rootScope.BeginLifetimeScope();

            var resolvedObject = childScope.Resolve<ITestInterfaceOne>();

            Assert.Equal(1, resolvedObject.DoWork());
        }
    }

    private static void RunTest(AutoMock mock)
    {
        SetUpExpectations(mock);

        var component = mock.Create<TestConsumesMultipleInterfaces>();
        component.RunAll();
    }

    private static void RunWithSingleExpectationTest(AutoMock mock)
    {
        mock.Mock<ITestInterfaceTwo>().Setup(x => x.RunTwo());

        var component = mock.Create<TestConsumesMultipleInterfaces>();
        component.RunAll();
    }

    private static void SetUpExpectations(AutoMock mock)
    {
        mock.Mock<ITestInterfaceTwo>().Setup(x => x.RunTwo());
        mock.Mock<ITestInterfaceOne>().Setup(x => x.RunOne());
    }

    private static void SetUpVerifiableExpectations(AutoMock mock)
    {
        mock.Mock<ITestInterfaceTwo>().Setup(x => x.RunTwo()).Verifiable();
        mock.Mock<ITestInterfaceOne>().Setup(x => x.RunOne()).Verifiable();
    }

    internal class ClassWithParameters
    {
        public bool InvokedSimpleConstructor
        {
            get;
        }

        public ClassWithParameters(int param1)
            : this(param1, TimeSpan.Zero)
        {
            InvokedSimpleConstructor = true;
        }

        public ClassWithParameters(int param1, TimeSpan param2)
        {
        }
    }

    public delegate int TestDelegate(int x);

    public abstract class AbstractTypeWithParameter
    {
        protected AbstractTypeWithParameter(int param)
        {
            Param = param;
        }

        public int Param
        {
            get;
        }

        public abstract int DoThing();
    }

    public abstract class AbstractTypeWithMultipleConstructors
    {
        protected AbstractTypeWithMultipleConstructors(int number)
        {
            Number = number;
        }

        protected AbstractTypeWithMultipleConstructors(string text)
        {
            Text = text;
        }

        public int Number
        {
            get;
        }

        public string? Text
        {
            get;
        }

        public abstract int DoThing();
    }

    internal class ConsumesDisposable
    {
        private readonly ITestDisposable _disposable;

        public ConsumesDisposable(ITestDisposable disposable)
        {
            _disposable = disposable;
        }
    }

    internal class DisposesDisposable : IDisposable
    {
        private readonly ITestDisposable _disposable;

        public DisposesDisposable(ITestDisposable disposable)
        {
            _disposable = disposable;
        }

        public bool Disposed
        {
            get; private set;
        }

        public void Dispose()
        {
            // Intentionally does not dispose of the dependency. Part of the
            // testing is to verify what happens when the dependency is not
            // disposed.
            Disposed = true;
        }

        public void DisposeDependency()
        {
            _disposable.Dispose();
        }
    }

    internal class RequiresAConcreteDisposableType
    {
        private readonly DisposesDisposable _disposesDisposable;

        public RequiresAConcreteDisposableType(DisposesDisposable disposesDisposable)
        {
            _disposesDisposable = disposesDisposable;
        }

        public bool DependencyDisposed => _disposesDisposable.Disposed;
    }

    internal class ConsumesConcreteTypeWithoutDefaultConstructor
    {
        private readonly TestConsumesConcreteClass _dependency;

        public ConsumesConcreteTypeWithoutDefaultConstructor(TestConsumesConcreteClass dependency)
        {
            // Issue #15
            // The dependency chain here is important because the test involves verifying
            // that mocking can handle downstream concrete types that don't have default dependencies.
            _dependency = dependency;
        }
    }
}
