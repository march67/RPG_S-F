namespace BackBase.API.IntegrationTests.Domain;

using BackBase.Domain.Common;

public sealed class EntityDomainTests
{
    private static readonly Guid SampleId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid OtherId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    private sealed class FooEntity : Entity
    {
        public FooEntity(Guid id)
        {
            Id = id;
        }
    }

    private sealed class BarEntity : Entity
    {
        public BarEntity(Guid id)
        {
            Id = id;
        }
    }

    // ----- equality by identity -----

    [Fact]
    public void Equals_SameTypeSameNonEmptyId_AreEqual()
    {
        var left = new FooEntity(SampleId);
        var right = new FooEntity(SampleId);

        Assert.True(left.Equals(right));
        Assert.True(left == right);
        Assert.False(left != right);
    }

    [Fact]
    public void Equals_SameTypeSameId_HashCodesMatch()
    {
        var left = new FooEntity(SampleId);
        var right = new FooEntity(SampleId);

        Assert.Equal(left.GetHashCode(), right.GetHashCode());
    }

    [Fact]
    public void Equals_SameIdDifferentRuntimeType_AreNotEqual()
    {
        var foo = new FooEntity(SampleId);
        var bar = new BarEntity(SampleId);

        Assert.False(foo.Equals(bar));
        Assert.False(foo == bar);
        Assert.True(foo != bar);
    }

    [Fact]
    public void Equals_SameTypeDifferentIds_AreNotEqual()
    {
        var left = new FooEntity(SampleId);
        var right = new FooEntity(OtherId);

        Assert.False(left.Equals(right));
        Assert.False(left == right);
        Assert.True(left != right);
    }

    // ----- transient instances (Id == Guid.Empty) -----

    [Fact]
    public void Equals_TwoTransientInstances_AreNotEqualByValue()
    {
        var left = new FooEntity(Guid.Empty);
        var right = new FooEntity(Guid.Empty);

        Assert.False(left.Equals(right));
        Assert.False(left == right);
        Assert.True(left != right);
    }

    [Fact]
    public void Equals_TransientInstanceComparedToItself_IsEqualByReference()
    {
        var entity = new FooEntity(Guid.Empty);

        Assert.True(entity.Equals(entity));
#pragma warning disable CS1718
        Assert.True(entity == entity);
        Assert.False(entity != entity);
#pragma warning restore CS1718
    }

    [Fact]
    public void Equals_TransientComparedToPersistedSameType_AreNotEqual()
    {
        var transient = new FooEntity(Guid.Empty);
        var persisted = new FooEntity(SampleId);

        Assert.False(transient.Equals(persisted));
        Assert.False(persisted.Equals(transient));
    }

    // ----- reference equality short-circuit -----

    [Fact]
    public void Equals_SameReference_IsEqual()
    {
        var entity = new FooEntity(SampleId);

        Assert.True(entity.Equals(entity));
#pragma warning disable CS1718
        Assert.True(entity == entity);
#pragma warning restore CS1718
    }

    // ----- null handling on operators -----

    [Fact]
    public void Operator_BothNull_AreEqual()
    {
        FooEntity? left = null;
        FooEntity? right = null;

        Assert.True(left == right);
        Assert.False(left != right);
    }

    [Fact]
    public void Operator_OneNull_AreNotEqual()
    {
        FooEntity? left = new FooEntity(SampleId);
        FooEntity? right = null;

        Assert.False(left == right);
        Assert.True(left != right);
        Assert.False(right == left);
        Assert.True(right != left);
    }

    [Fact]
    public void Equals_ComparedToNonEntity_IsNotEqual()
    {
        var entity = new FooEntity(SampleId);

        Assert.False(entity.Equals("not-an-entity"));
        Assert.False(entity.Equals(null));
    }

    // ----- GetHashCode stability -----

    [Fact]
    public void GetHashCode_IsStableAcrossCalls()
    {
        var entity = new FooEntity(SampleId);

        var first = entity.GetHashCode();
        var second = entity.GetHashCode();

        Assert.Equal(first, second);
    }
}
