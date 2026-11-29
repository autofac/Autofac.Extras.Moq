// Copyright (c) Autofac Project. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace Autofac.Extras.Moq.Specification.Test.Stubs;

public interface ITestDisposable : IDisposable
{
    bool Disposed
    {
        get;
    }
}
