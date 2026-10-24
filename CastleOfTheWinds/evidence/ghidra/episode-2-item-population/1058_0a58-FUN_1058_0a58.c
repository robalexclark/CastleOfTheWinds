// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1058:0a58; signature and types are provisional.
// Calls: [KERNEL::LOCALLOCK, KERNEL::LOCALUNLOCK, FUN_1050_0162, FUN_1040_031a, FUN_1050_0066, FUN_1058_29f8, KERNEL::LOCALREALLOC, FUN_1050_07c0]
// Callers: [FUN_1050_07c0]

int __stdcall16far FUN_1058_0a58(uint param_1,undefined2 param_2,uint param_3,int param_4)

{
  undefined1 *puVar1;
  int iVar2;
  uint uVar3;
  int iVar4;
  uint *puVar5;
  int *piVar6;
  undefined2 uVar7;
  int local_8;
  
  iVar2 = param_4;
  puVar1 = (undefined1 *)LOCALLOCK();
  if ((param_3 == 0) && ((param_1 & 0x40) == 0)) goto LAB_1058_0a9d;
  for (; (((param_1 & 4) != 0 && (param_3 < 10)) ||
         ((((param_1 & 1) != 0 && (9 < param_3)) && (param_3 < 0xc)))); param_3 = param_3 & 0xff) {
LAB_1058_0a9d:
    param_3 = FUN_1058_29f8(param_1,0xe,0x22a,0x32f0,param_2);
  }
  *puVar1 = 0x10;
  puVar1[1] = (undefined1)param_3;
  iVar4 = param_3 * 0x26;
  uVar7 = *(undefined2 *)(iVar4 + 0xc84);
  *(undefined2 *)(puVar1 + 2) = *(undefined2 *)(iVar4 + 0xc82);
  *(undefined2 *)(puVar1 + 4) = uVar7;
  uVar7 = *(undefined2 *)(iVar4 + 0xc88);
  *(undefined2 *)(puVar1 + 0xc) = *(undefined2 *)(iVar4 + 0xc86);
  *(undefined2 *)(puVar1 + 0xe) = uVar7;
  uVar7 = *(undefined2 *)(iVar4 + 0xc8c);
  *(undefined2 *)(puVar1 + 0x10) = *(undefined2 *)(iVar4 + 0xc8a);
  *(undefined2 *)(puVar1 + 0x12) = uVar7;
  uVar7 = *(undefined2 *)(iVar4 + 0xc90);
  *(undefined2 *)(puVar1 + 0x14) = *(undefined2 *)(iVar4 + 0xc8e);
  *(undefined2 *)(puVar1 + 0x16) = uVar7;
  uVar7 = *(undefined2 *)(iVar4 + 0xc94);
  *(undefined2 *)(puVar1 + 0x18) = *(undefined2 *)(iVar4 + 0xc92);
  *(undefined2 *)(puVar1 + 0x1a) = uVar7;
  uVar7 = *(undefined2 *)(iVar4 + 0xc98);
  *(undefined2 *)(puVar1 + 0x1c) = *(undefined2 *)(iVar4 + 0xc96);
  *(undefined2 *)(puVar1 + 0x1e) = uVar7;
  uVar7 = *(undefined2 *)(iVar4 + 0xc9c);
  *(undefined2 *)(puVar1 + 0x20) = *(undefined2 *)(iVar4 + 0xc9a);
  *(undefined2 *)(puVar1 + 0x22) = uVar7;
  uVar7 = *(undefined2 *)(iVar4 + 0xc84);
  *(undefined2 *)(puVar1 + 2) = *(undefined2 *)(iVar4 + 0xc82);
  *(undefined2 *)(puVar1 + 4) = uVar7;
  *(uint *)(puVar1 + 8) =
       *(uint *)(puVar1 + 8) ^
       ((byte)((byte)(((uint)*(byte *)(iVar4 + 0xc7e) << 0xc) >> 8) ^ puVar1[9]) & 0x10) << 8;
  uVar7 = 0x1058;
  *(uint *)(puVar1 + 8) =
       *(uint *)(puVar1 + 8) ^
       ((byte)((byte)(((uint)*(byte *)(iVar4 + 0xc80) << 0xd) >> 8) ^ puVar1[9]) & 0x20) << 8;
  puVar1[9] = puVar1[9] | 1;
  if ((param_3 < 10) || (0xc < param_3)) {
    if (param_3 == 0xd) {
      LOCALUNLOCK(0x1058,param_4,iVar2);
      iVar2 = param_4;
      param_4 = LOCALREALLOC(0x32f0,0x42,0x41);
      if (param_4 == 0) {
        return 0;
      }
      uVar7 = 0x32f0;
      iVar2 = LOCALLOCK(0x32f0,param_4,iVar2);
      *(byte *)(iVar2 + 9) = *(byte *)(iVar2 + 9) | 0x40;
      *(undefined2 *)(iVar2 + 0x26) = 4;
      *(undefined2 *)(iVar2 + 0x24) = 4;
      for (puVar5 = (uint *)(iVar2 + 0x28); puVar5 < (uint *)(iVar2 + 0x3cU);
          puVar5 = (uint *)((int)puVar5 + 5)) {
        *puVar5 = *puVar5 & 0xff92 | 0x12;
      }
    }
  }
  else {
    *(uint *)(puVar1 + 8) = *(uint *)(puVar1 + 8) & 0xfbff | 0x200;
  }
  if ((param_3 != 0) && ((param_1 & 0x20) != 0)) {
    piVar6 = (int *)(iVar4 + 0xc9e);
    local_8 = 3;
    do {
      uVar7 = 0x1058;
      iVar2 = *piVar6;
      if (iVar2 != 0) {
        if ((param_1 & 0x80) == 0) {
          uVar7 = 0x1040;
          uVar3 = FUN_1040_031a(100);
          if (0x31 < uVar3) goto LAB_1058_0c60;
        }
        if (iVar2 == 0x15) {
          iVar2 = 0;
        }
        uVar7 = 0x1050;
        iVar2 = FUN_1050_07c0(param_1,0,iVar2,param_2);
        if (iVar2 != 0) {
          uVar7 = 0x1050;
          iVar4 = FUN_1050_0162(1,0xffff,param_4,iVar2);
          if (iVar4 == 0) {
            uVar7 = 0x1050;
            FUN_1050_0066(iVar2);
          }
        }
      }
LAB_1058_0c60:
      piVar6 = piVar6 + 1;
      local_8 = local_8 + -1;
    } while (local_8 != 0);
  }
  LOCALUNLOCK(uVar7,param_4);
  return param_4;
}


