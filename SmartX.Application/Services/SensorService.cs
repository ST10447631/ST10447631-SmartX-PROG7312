using SmartX.Application.DTOs;
using SmartX.Application.Exceptions;
using SmartX.Application.Interfaces;
using SmartX.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace SmartX.Application.Services
{
    public interface ISensorService
    {
        SensorResponseDto Register(SensorRegistrationDto dto);
        IReadOnlyList<SensorResponseDto> GetAll();
    }

    public class SensorService(
        ISensorRepository repository,
        IZoneValidationService zoneValidator) : ISensorService
    {
        public SensorResponseDto Register(SensorRegistrationDto dto)
        {
            SensorNode? parent = dto.ParentZoneId is not null
                ? repository.GetZone(dto.ParentZoneId)
                : null;

            
            if (dto.ParentZoneId is not null && parent is null)
                throw new InvalidZoneChainException(dto.ParentZoneId);

            var node = new SensorNode
            {
                DeviceMac = dto.DeviceMac,
                ZoneId = dto.ZoneId,
                Category = dto.Category,
                ParentZone = parent
            };

            repository.Register(node);

            bool chainValid = zoneValidator.IsZoneChainValid(node.ZoneId);

            return new SensorResponseDto(
                node.DeviceMac, node.ZoneId, node.Category, chainValid, node.AttachedFileNames);
        }

        public IReadOnlyList<SensorResponseDto> GetAll() =>
            repository.GetAll()
                .Select(n => new SensorResponseDto(
                    n.DeviceMac, n.ZoneId, n.Category,
                    zoneValidator.IsZoneChainValid(n.ZoneId), n.AttachedFileNames))
                .ToList();
    }
}
