using System;
using System.Collections.Generic;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;

namespace Mapster.Tests
{
    [TestClass]
    public class WhenPreserveReference
    {
        [TestCleanup]
        public void Teardown()
        {
            TypeAdapterConfig.GlobalSettings.Default.Settings.PreserveReference = false;
        }

        [TestMethod]
        public void Preserve_Reference_For_List()
        {
            TypeAdapterConfig.GlobalSettings.Default.Settings.PreserveReference = true;

            var poco = new SimplePoco {Id = Guid.NewGuid(), Name = "TestName"};

            var array = new[] {poco, poco};

            var array2 = TypeAdapter.Adapt<SimplePoco[], SimpleDto[]>(array);

            array2[0].ShouldBeSameAs(array2[1]);
        }

        [TestMethod]
        public void Preserve_Reference_For_Circular_Reference()
        {
            TypeAdapterConfig.GlobalSettings.Default.Settings.PreserveReference = true;

            var node1 = new LinkNode {Id = Guid.NewGuid()};
            var node2 = new LinkNode {Id = Guid.NewGuid()};
            node1.AttachRight(node2);

            var another = TypeAdapter.Adapt<LinkNode>(node1);
            var another2 = another.Right;
            another.ShouldBeSameAs(another2.Left);
        }

        [TestMethod]
        public void MapSameReferenceToDifferentTypes()
        {
            var config = new TypeAdapterConfig();
            config.Default.PreserveReference(true);

            var employee = new Employee { Id = 1, Name = "Name" };

            var department = new Department
            {
                Manager = employee,
                Supervisor = employee
            };

            var result = department.Adapt<DepartmentDto>(config);
            result.Manager.Id.ShouldBe(employee.Id);
            result.Manager.Name.ShouldBe(employee.Name);
            result.Supervisor.Id.ShouldBe(employee.Id);
            result.Supervisor.Name.ShouldBe(employee.Name);
        }

        /// <summary>
        /// https://github.com/MapsterMapper/Mapster/issues/1079
        /// </summary>
        [TestMethod]
        public void Preserve_Reference_For_Circular_Reference_To_Record()
        {
            var config = new TypeAdapterConfig();
            config.Default.PreserveReference(true);

            var node = new Node1079 { Id = 1, Next = new Node1079 { Id = 2 } };
            node.Next.Next = node;

            var result = node.Adapt<NodeRecord1079>(config);

            result.Id.ShouldBe(1);
            result.Next.Id.ShouldBe(2);
            result.Next.Next.ShouldBeSameAs(result);
        }

        [TestMethod]
        public void Preserve_Reference_For_Circular_Reference_To_Record_In_Collection()
        {
            var config = new TypeAdapterConfig();
            config.Default.PreserveReference(true);

            var order = new Order1079 { Id = 1 };
            order.Items.Add(new OrderItem1079 { Id = 10, Order = order });
            order.Items.Add(new OrderItem1079 { Id = 11, Order = order });

            var result = order.Adapt<OrderRecord1079>(config);

            result.Items.Count.ShouldBe(2);
            result.Items[0].Order.ShouldBeSameAs(result);
            result.Items[1].Order.ShouldBeSameAs(result);
        }

        [TestMethod]
        public void Preserve_Reference_For_Circular_Reference_To_Record_When_MapToTarget()
        {
            var config = new TypeAdapterConfig();
            config.Default.PreserveReference(true);

            var node = new Node1079 { Id = 1 };
            node.Next = node;
            var destination = new NodeRecord1079 { Id = 5, Name = "kept" };

            var result = node.Adapt(destination, config);

            result.Id.ShouldBe(1);
            result.Name.ShouldBe("kept");
            result.Next.ShouldBeSameAs(result);
            destination.Next.ShouldBeNull();
        }

        [TestMethod]
        public void Preserve_Reference_For_Circular_Reference_To_Required_Member()
        {
            var config = new TypeAdapterConfig();
            config.Default.PreserveReference(true);

            var node = new Node1079 { Id = 1 };
            node.Next = node;

            var result = node.Adapt<NodeRequired1079>(config);

            result.Id.ShouldBe(1);
            result.Next.ShouldBeSameAs(result);
        }

        #region TestClasses

        public class Node1079
        {
            public int Id { get; set; }
            public Node1079 Next { get; set; }
        }

        public record NodeRecord1079
        {
            public int Id { get; init; }
            public string Name { get; init; }
            public NodeRecord1079 Next { get; init; }
        }

        public class NodeRequired1079
        {
            public required int Id { get; set; }
            public required NodeRequired1079 Next { get; set; }
        }

        public class Order1079
        {
            public int Id { get; set; }
            public List<OrderItem1079> Items { get; set; } = new();
        }

        public class OrderItem1079
        {
            public int Id { get; set; }
            public Order1079 Order { get; set; }
        }

        public record OrderRecord1079
        {
            public int Id { get; init; }
            public List<OrderItemRecord1079> Items { get; init; }
        }

        public record OrderItemRecord1079
        {
            public int Id { get; init; }
            public OrderRecord1079 Order { get; init; }
        }

        public class SimplePoco
        {
            public Guid Id { get; set; }
            public string Name { get; set; }
        }

        public class SimpleDto
        {
            public Guid Id { get; set; }
            public string Name { get; set; }
        }

        public class LinkNode
        {
            public Guid Id { get; set; }
            public LinkNode Left { get; set; }
            public LinkNode Right { get; set; }

            public void AttachRight(LinkNode another)
            {
                this.Right = another;
                another.Left = this;
            }
            public void AttachLeft(LinkNode another)
            {
                this.Left = another;
                another.Right = this;
            }
        }

        public class DepartmentDto
        {
            public EmployeeDto Manager { get; set; }
            public PersonDto Supervisor { get; set; }
        }

        public class Department
        {
            public Employee Manager { get; set; }
            public Employee Supervisor { get; set; }
        }

        public class Employee
        {
            public int Id { get; set; }
            public string Name { get; set; }
        }

        public class EmployeeDto
        {
            public int Id { get; set; }
            public string Name { get; set; }
        }

        public class PersonDto
        {
            public int Id { get; set; }
            public string Name { get; set; }
        }

        #endregion
    }
}